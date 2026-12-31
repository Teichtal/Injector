using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Minjector
{
    public class RepoLoader
    {
        static readonly HttpClient client = new HttpClient();

        record DllFile(string Name, string Path);

        private static Random random = new Random();

        public static string RandomString(int length)
        {
            const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            return new string(Enumerable.Repeat(chars, length)
                .Select(s => s[random.Next(s.Length)]).ToArray());
        }

        public static async Task<string> Download()
        {
            client.DefaultRequestHeaders.UserAgent.ParseAdd(RandomString(12));

            Console.Write("GitHub Repository URL: ");
            string? input = Console.ReadLine();

            if (!Uri.TryCreate(input, UriKind.Absolute, out Uri? uri) ||
                uri.Host != "github.com")
            {
                Console.WriteLine("[!] Invalid GitHub URL!");
                await Task.Delay(2000);
                return string.Empty;
            }

            string[] parts = uri.AbsolutePath.Trim('/')
                .Split('/', StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length < 2)
            {
                Console.WriteLine("[!] Invalid repository URL!");
                await Task.Delay(2000);
                return string.Empty;
            }

            string owner = parts[0];
            string repo = parts[1].Replace(".git", "");

            try
            {
                // Get repository information
                Console.WriteLine("\nFetching repository information...");

                string repoUrl =
                    $"https://api.github.com/repos/{owner}/{repo}";

                string repoJson = await client.GetStringAsync(repoUrl);

                using JsonDocument repoDoc = JsonDocument.Parse(repoJson);

                string branch = repoDoc.RootElement
                    .GetProperty("default_branch").GetString()!;

                Console.WriteLine("[*] Searching for DLL files...");

                string treeUrl =
                    $"https://api.github.com/repos/{owner}/{repo}/git/trees/{Uri.EscapeDataString(branch)}?recursive=1";

                string treeJson = await client.GetStringAsync(treeUrl);

                using JsonDocument treeDoc = JsonDocument.Parse(treeJson);

                var tree = treeDoc.RootElement.GetProperty("tree");

                List<DllFile> dlls = new();

                foreach (var item in tree.EnumerateArray())
                {
                    if (item.GetProperty("type").GetString() != "blob")
                        continue;

                    string path = item.GetProperty("path").GetString()!;

                    if (path.EndsWith(".dll",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        dlls.Add(new DllFile(
                            Path.GetFileName(path),
                            path
                        ));
                    }
                }

                if (dlls.Count == 0)
                {
                    Console.WriteLine("[!] No DLL files found!");
                    return string.Empty;
                }

             
                Console.WriteLine($"\n[+] Found {dlls.Count} DLL(s):\n");

                for (int i = 0; i < dlls.Count; i++)
                {
                    Console.WriteLine($"{i + 1} - {dlls[i].Name}");
                }

             
                Console.Write("\nSelect DLL (index): ");

                if (!int.TryParse(Console.ReadLine(), out int selection) ||
                    selection < 1 || selection > dlls.Count)
                {
                    Console.WriteLine("[!] Invalid selection!");
                    return string.Empty;
                }

                DllFile selected = dlls[selection - 1];

                
                Console.WriteLine($"\n[+] Downloading {selected.Name}...\n");

                string encodedPath = string.Join("/",
                    selected.Path.Split('/')
                        .Select(Uri.EscapeDataString));

                string encodedBranch = Uri.EscapeDataString(branch);

                string downloadUrl =
                    $"https://raw.githubusercontent.com/{owner}/{repo}/{encodedBranch}/{encodedPath}";

                using HttpResponseMessage response =
                    await client.GetAsync(
                        downloadUrl,
                        HttpCompletionOption.ResponseHeadersRead
                    );

                response.EnsureSuccessStatusCode();

                long? totalBytes = response.Content.Headers.ContentLength;

                await using Stream inputStream =
                    await response.Content.ReadAsStreamAsync();

                await using FileStream outputStream =
                    new FileStream(
                        selected.Name,
                        FileMode.Create,
                        FileAccess.Write,
                        FileShare.None
                    );

                byte[] buffer = new byte[81920];
                long downloaded = 0;
                int bytesRead;

                while ((bytesRead = await inputStream.ReadAsync(buffer)) > 0)
                {
                    await outputStream.WriteAsync(buffer.AsMemory(0, bytesRead));

                    downloaded += bytesRead;

                    if (totalBytes.HasValue && totalBytes.Value > 0)
                    {
                        double percentage =
                            (double)downloaded / totalBytes.Value * 100;

                        int progress = (int)(percentage / 2);

                        Console.Write(
                            $"\r[{new string('#', progress)}" +
                            $"{new string('-', 50 - progress)}] " +
                            $"{percentage:F1}% " +
                            $"({FormatBytes(downloaded)} / " +
                            $"{FormatBytes(totalBytes.Value)})   "
                        );
                    }
                    else
                    {
                        Console.Write(
                            $"\rDownloaded: {FormatBytes(downloaded)}   "
                        );
                    }
                }

                Console.WriteLine("\n\nDownload completed!");
                Console.WriteLine($"[+] Saved as: {Path.GetFileName(selected.Name)}");

                return Path.GetFullPath(selected.Name);
            }
            catch (HttpRequestException ex)
            {
                Console.WriteLine($"\nHTTP Error: {ex.Message}");
                return string.Empty;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\nError: {ex.Message}");
                return string.Empty;
            }
        }

        static string FormatBytes(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB" };

            double size = bytes;
            int order = 0;

            while (size >= 1024 && order < sizes.Length - 1)
            {
                order++;
                size /= 1024;
            }

            return $"{size:F2} {sizes[order]}";
        }
    }
}
