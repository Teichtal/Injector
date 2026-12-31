
using Minjector;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;

class Program
{
    [DllImport("kernel32.dll")]
    public static extern IntPtr OpenProcess(int dwDesiredAccess, bool bInheritHandle, int dwProcessId);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
    public static extern IntPtr GetModuleHandle(string lpModuleName);

    [DllImport("kernel32", CharSet = CharSet.Ansi, ExactSpelling = true, SetLastError = true)]
    static extern IntPtr GetProcAddress(IntPtr hModule, string procName);

    [DllImport("kernel32.dll", SetLastError = true, ExactSpelling = true)]
    static extern IntPtr VirtualAllocEx(IntPtr hProcess, IntPtr lpAddress,
        uint dwSize, uint flAllocationType, uint flProtect);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool WriteProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, uint nSize, out UIntPtr lpNumberOfBytesWritten);

    [DllImport("kernel32.dll")]
    static extern IntPtr CreateRemoteThread(IntPtr hProcess,
        IntPtr lpThreadAttributes, uint dwStackSize, IntPtr lpStartAddress, IntPtr lpParameter, uint dwCreationFlags, IntPtr lpThreadId);

    // privileges
    const int PROCESS_CREATE_THREAD = 0x0002;
    const int PROCESS_QUERY_INFORMATION = 0x0400;
    const int PROCESS_VM_OPERATION = 0x0008;
    const int PROCESS_VM_WRITE = 0x0020;
    const int PROCESS_VM_READ = 0x0010;

    // used for memory allocation
    const uint MEM_COMMIT = 0x00001000;
    const uint MEM_RESERVE = 0x00002000;
    const uint PAGE_READWRITE = 4;


    static async Task Main(string[] args)
    {
        Program p = new Program();

        if (args.Length > 0)
        {
            Console.WriteLine("Skipping config.");
            Console.WriteLine($"Args: ");
            foreach (string arg in args)
                Console.WriteLine(arg);

            string? shortcutDllPath = null;
            string? shortcutProcName = null;

            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i].Equals("--dll", StringComparison.OrdinalIgnoreCase))
                    shortcutDllPath = args[++i];
                else if (args[i].Equals("--process", StringComparison.OrdinalIgnoreCase))
                    shortcutProcName = args[++i];
            }

            if (!string.IsNullOrWhiteSpace(shortcutDllPath) &&
                !string.IsNullOrWhiteSpace(shortcutProcName))
            {
                Settings.argsLaunch = true;
                await p.injectorMenu(shortcutDllPath, shortcutProcName);
                return;
            }

            Console.WriteLine("Invalid shortcut arguments. Expected --process <name> --dll <path>.");
            return;
        }


        Console.ForegroundColor = ConsoleColor.Gray;
        Console.WriteLine("Looking for config.json...");
        if (File.Exists("config.json") && Settings.LoadJson())
        {
            Console.WriteLine("Loaded config.json.");
        }
        else
        {
            Console.WriteLine("Using default values.");
            Settings.dllPath = "SELECT A PATH!!";
            Settings.procName = "SELECT A PROCESS!!";
            if (Settings.SaveJson())
                Console.WriteLine("Created config.json.");
                
        }
        await Task.Delay(1000);
        await p.menuBullshit();
    }

    async Task injectorMenu(string dllPath, string procName)
    {
      
        injector injector = new injector();

        if (injector.get_pid(procName) == 0)
        {
            if (Settings.argsLaunch)
                Environment.Exit(0);
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("Process is not running (pid = 0)!");
            await menuBullshit();
        }

        using var cts = new CancellationTokenSource();
        var loadingTask = LoadingAnimation($"Injecting {Path.GetFileName(dllPath)} into {procName} [{injector.get_pid(procName)}]...", cts.Token);
        bool injected = await injector.Inject(dllPath, procName);
        cts.Cancel();
        await loadingTask;
        Console.WriteLine();
        string message = string.Empty;
        if (injected)
        {
            if (Settings.argsLaunch) Environment.Exit(0);
            message = $"Successfully injected {Path.GetFileName(dllPath)} into {procName}";
            Console.ForegroundColor = ConsoleColor.Green;
        }
        else
        {
            Console.ForegroundColor = ConsoleColor.Red;
        }
        
        Console.WriteLine(injected ? message : "Failed to inject");
        Console.WriteLine("Show Injection Logs? [y/n]");
        string showoutputLog = Console.ReadLine();
        if (showoutputLog == "y" || showoutputLog == "yes")
        {
            Console.WriteLine(Environment.NewLine + "======================================================" + Environment.NewLine);

            foreach (string line in injector.injectorOutput) 
            {
                Console.WriteLine(line);
            }

            Console.WriteLine(Environment.NewLine + "======================================================" + Environment.NewLine);
        }

        Console.WriteLine("Click any key to return to the main menu!");
        Console.ReadKey();
        if (Settings.argsLaunch) Environment.Exit(0);
        await menuBullshit();

    }

    async Task LoadingAnimation(string text, CancellationToken token)
    {
        var loaderChars = new[] { '/', '-', '\\', '|' };
        var a = 0;

        while (!token.IsCancellationRequested)
        {
            Console.Write($"\r{text} {loaderChars[a++ % loaderChars.Length]}");
            await Task.Delay(200);
        }

        Console.Write("\r" + new string(' ', text.Length + 3) + "\r");
    }
    async Task menuBullshit()
    {
        string dllPath = Settings.dllPath;
        string procName = Settings.procName;

        Console.Title = "Minjector - main";
        Console.Clear();
        Console.ForegroundColor = ConsoleColor.Cyan;
        Console.WindowHeight = 25;
        Console.WindowWidth = 75;
        Console.WriteLine(
            $"Selected DLL: {Path.GetFileNameWithoutExtension(dllPath)}" +
             $"{Environment.NewLine}" +
             $"Selected Process: {procName}" +
             $"{Environment.NewLine}");
        
        Console.ForegroundColor = ConsoleColor.Magenta;
        
        Console.WriteLine(
            $"[1] Inject DLL" +
            $"{Environment.NewLine}" +
            $"[2] Change DLL or Process" +
            $"{Environment.NewLine}" +
            $"[3] Create Shortcut" +
            $"{Environment.NewLine}" +
            $"[4] Download from Repository" +
            $"{Environment.NewLine}" +
            $"[5] Exit" +
            $"{Environment.NewLine}");

        string choice = Console.ReadLine();
        switch (choice)
        {
            case "1":
                Console.Clear();
                if (injector.get_pid(procName) == 0)
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("[!] Invalid PID. Process is not running!");
                    for (int i = 5; i > 0; i--)
                    {
                        Console.WriteLine($"[*] Returning in {i} Seconds");
                        await Task.Delay(1000);
                    }
                    await menuBullshit();
                }

                if (!File.Exists(dllPath))
                {
                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("[!] Invalid File. File not found!");
                    for (int i = 5; i > 0; i--)
                    {
                        Console.WriteLine($"[*] Returning in {i} Seconds");
                        await Task.Delay(1000);
                    }
                    await menuBullshit();
                }


                await injectorMenu(dllPath, procName);
                break;
            case "2":
                Console.Clear();
                bool menu2 = true;

                while (menu2)
                {
                    Console.Title = "Minjector - Settings";
                    Console.Clear();
                    Console.ForegroundColor = ConsoleColor.DarkMagenta;
                    Console.WriteLine(
                        "[1] Change DLL File" + Environment.NewLine +
                        "[2] Change Process" + Environment.NewLine +
                        "[3] Return"
                    );

                    string choice2 = Console.ReadLine();
                    Console.Clear();
                    if (choice2 == "1")
                    {
                        Console.WindowWidth = 100;
                        Console.Title = "Minjector - Settings - DLL Selector";
                        Console.WriteLine("Please paste your Path in here:");
                        string path = Console.ReadLine();

                        if (File.Exists(path) &&
                            path.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                        {
                            Console.WriteLine("[+] DLL File set.");
                            Settings.dllPath = path;
                        }
                        else
                        {
                            Console.WriteLine("[!] Invalid File!");
                            await Task.Delay(2000);
                            continue;
                        }
                    }
                    else if (choice2 == "2")
                    {
                        Console.Title = "Minjector - Settings - Process Selector";
                        Console.WriteLine("Please type in here the Name of the Process:");
                        string proc = Console.ReadLine();

                        if (string.IsNullOrWhiteSpace(proc))
                        {
                            Console.WriteLine("[!] Invalid process name!");
                            continue;
                        }

                        if (injector.get_pid(proc) == 0)
                        {
                            Console.WriteLine($"[*] Process: {proc} is not running. Are you sure that this is the correct process? [y/n]");

                            string confirmProc = Console.ReadLine();

                            if (!confirmProc.Equals("y", StringComparison.OrdinalIgnoreCase))
                                continue;
                        }

                        Settings.procName = proc;
                        Console.WriteLine($"[+] Process set to: {proc}");

                        await Task.Delay(1500);
                    }
                    else if (choice2 == "3")
                    {
                        menu2 = false;
                        Settings.SaveJson();
                    }
                }
                await menuBullshit();
                break;
            case "3":
                Console.Clear();
                Console.Title = "Minjector - Shortcut manager";
                Console.ForegroundColor = ConsoleColor.White;
                Console.WriteLine("Enter the name of the shortcut: ");
                string sName = (Console.ReadLine() ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(sName))
                {
                    Console.WriteLine("[!] Shortcut name cannot be empty.");
                    await Task.Delay(1500);
                    await menuBullshit();
                    break;
                }

                Console.WriteLine($"Do you want to use the currently set dll? ({Path.GetFileName(Settings.dllPath)}) [y/n]");
                string yn = (Console.ReadLine() ?? string.Empty).Trim();
                string sPath;

                if (yn.Equals("n", StringComparison.OrdinalIgnoreCase))
                {
                    while (true)
                    {
                        Console.WriteLine("Paste your path here: ");
                        sPath = (Console.ReadLine() ?? string.Empty).Trim().Trim('"');
                        if (File.Exists(sPath) && sPath.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
                        {
                            break;
                        }

                        Console.WriteLine("[!] Invalid File!");
                    }
                }
                else
                {
                    sPath = Settings.dllPath.Trim();
                }
                
                Console.WriteLine($"Do you want to use the currently set process? ({Path.GetFileName(Settings.procName)}) [y/n]");
                string yn1 = (Console.ReadLine() ?? string.Empty).Trim();
                string sProc;

                if (yn.Equals("n", StringComparison.OrdinalIgnoreCase))
                {
                    while (true)
                    {
                        Console.WriteLine("Type the Process Name: ");
                        sProc = (Console.ReadLine() ?? string.Empty).Trim().Trim('"');
                        break;
                    }
                }
                else
                {
                    sProc = Settings.procName;
                }

                Console.WriteLine("Enter your description: ");
                string sDescription = Console.ReadLine() ?? string.Empty;

                try
                {
                    ShortcutManager.CreateShortcut(
                        sName,
                        $"--process \"{sProc}\" --dll \"{sPath}\"",
                        sDescription);
                    Settings.shortcuts.Add(sName);
                    Settings.SaveJson();
                    Console.WriteLine("[+] Shortcut created on the desktop.");
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[!] Could not create shortcut: {ex.Message}");
                }

                await Task.Delay(1500);
                await menuBullshit();
                break;
            case "4":

                Console.Title = "Minjector - Repo Browser";
                Console.Clear();
                Console.ForegroundColor = ConsoleColor.White;
                string file = await RepoLoader.Download();
                if (!string.IsNullOrEmpty(file))
                {
                    Console.WriteLine("Do you want to save the new dll to the config? [y/n]");
                    Settings.dllPath = file;
                    string yn2 = Console.ReadLine();
                    if (yn2 == "y")
                        Settings.SaveJson();
                }

                await menuBullshit();
                break;
            case "5":
                Environment.Exit(0);
                break;
            default:
                Console.WriteLine("Invalid choice!");
                await menuBullshit();
                break;
        }
    }
    
}



