using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;

namespace Minjector
{
    public class injector
    {
        #region InjectionImports
        [DllImport("kernel32.dll")]
        public static extern IntPtr OpenProcess(IntPtr dwDesiredAccess, bool bInheritHandle, uint processId);

        [DllImport("kernel32.dll")]
        public static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll")]
        public static extern IntPtr VirtualAllocEx(IntPtr hProcess, IntPtr lpAddress, uint dwSize, uint flAllocationType, uint flProtect);

        [DllImport("kernel32.dll")]
        public static extern bool WriteProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, char[] lpBuffer, int nSize, out IntPtr lpNumberOfBytesWritten);

        [DllImport("kernel32.dll")]
        public static extern IntPtr GetProcAddress(IntPtr hModule, string procName);

        [DllImport("kernel32.dll")]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("kernel32.dll")]
        public static extern IntPtr CreateRemoteThread(IntPtr hProcess, IntPtr lpThreadAttributes, uint dwStackSize, IntPtr lpStartAddress, IntPtr lpParameter, uint dwCreationFlags, ref IntPtr lpThreadId);

        [DllImport("kernel32.dll")]
        public static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);

        [DllImport("kernel32.dll")]
        public static extern bool VirtualFreeEx(IntPtr hProcess, IntPtr lpAddress, int dwSize, IntPtr dwFreeType);

        [DllImport("user32.dll")]
        public static extern IntPtr FindWindow(String lpClassName, String lpWindowName);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);
        #endregion

        public List<string> injectorOutput = new List<string>();


        public async Task<bool> Inject(string path, string procName)
        {
            if (!File.Exists(path))
            {
                injectorOutput.Add("[!] DLL not found, your Antivirus might have deleted it.");
                return false;
            }
          
            if (File.ReadAllBytes(path).Length < 10)
            {
                injectorOutput.Add("[!] DLL broken (Less than 10 bytes)");
                return false;
            }

            else
            {
                injectorOutput.Add($"[*] DLL Size: {new FileInfo(path).Length / 1024 / 1024} MB");
            }


            try
            {
                var fileInfo = new FileInfo(path);
                var accessControl = fileInfo.GetAccessControl();
                accessControl.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier("S-1-15-2-1"), FileSystemRights.FullControl, InheritanceFlags.None, PropagationFlags.NoPropagateInherit, AccessControlType.Allow));
                fileInfo.SetAccessControl(accessControl);
                injectorOutput.Add("[+] Permissions Set!");
            }
            catch (Exception)
            {
                injectorOutput.Add("[!] Could not set permissions, try running the injector as admin.");
                return false;
            }


            var processes = Process.GetProcessesByName(procName);
            var process = Process.GetProcessesByName(procName)
            .FirstOrDefault(p =>
                {
                    try
                    {
                        return p.Responding;
                    }
                    catch
                    {
                        return false;
                    }
                });

            if (process is null)
            {
                injectorOutput.Add($"[!] No responsive process found: {procName}");
                return false;
            }

                for (int i = 0; i < process.Modules.Count; i++)
                {
                    if (process.Modules[i].FileName == path)
                    {
                        injectorOutput.Add("[*] Already injected!");
                        return false;
                    }
                }

            IntPtr handle = OpenProcess((IntPtr)2035711, false, (uint)process.Id);
            if (handle == IntPtr.Zero || !process.Responding)
            {
                injectorOutput.Add("[!] Failed to get process handle");
                return false;
            }
            else
            {
                injectorOutput.Add("[+] Created process handle");
            }

            IntPtr p1 = VirtualAllocEx(handle, IntPtr.Zero, (uint)(path.Length + 1), 12288U, 64U);
            WriteProcessMemory(handle, p1, path.ToCharArray(), path.Length, out IntPtr p2);
            IntPtr procAddress = GetProcAddress(GetModuleHandle("kernel32.dll"), "LoadLibraryA");
            IntPtr p3 = CreateRemoteThread(handle, IntPtr.Zero, 0U, procAddress, p1, 0U, ref p2);
            if (p3 == IntPtr.Zero)
            {
                injectorOutput.Add("[!] Failed to create remote thread");
                return false;
            }
            else
            {
                injectorOutput.Add("[+] Created remote thread");
            }

                uint n = WaitForSingleObject(p3, 5000);
            if (n == 128L || n == 258L)
            {
                CloseHandle(p3);
                injectorOutput.Add("[+] Closed handle");
            }
            else
            {
                VirtualFreeEx(handle, p1, 0, (IntPtr)32768);
                injectorOutput.Add($"[+] FreeEx: handle {handle}, lp {p1}");
                if (p3 != IntPtr.Zero)
                    CloseHandle(p3);
                if (handle != IntPtr.Zero)
                    CloseHandle(handle);
            }
            await Task.Delay(1000);
            return true;
        }

        public static int get_pid(string procName)
        {
            var process = Process.GetProcessesByName(procName).FirstOrDefault();
            if (process != null)
                return process.Id;
            else
                return 0;

        }

    }
}

