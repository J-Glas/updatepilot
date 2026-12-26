using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Security.Principal;
using System.Text;
using System.Windows.Forms;

[assembly: AssemblyTitle("Updatenheimer Setup")]
[assembly: AssemblyProduct("Updatenheimer")]
[assembly: AssemblyVersion("0.1.0.0")]
[assembly: AssemblyInformationalVersion("0.1.0-preview.3")]

namespace Pilot.Packaging
{
    internal sealed class Setup
    {
        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int count, IntPtr data, uint flags);
            void GetIDList(out IntPtr list);
            void SetIDList(IntPtr list);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder name, int count);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string name);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder dir, int count);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string dir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder args, int count);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string args);
            void GetHotkey(out short key);
            void SetHotkey(short key);
            void GetShowCmd(out int cmd);
            void SetShowCmd(int cmd);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder icon, int count, out int index);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string icon, int index);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string path, uint reserved);
            void Resolve(IntPtr hwnd, uint flags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string path);
        }

        private const string App = "Updatenheimer";
        private readonly string folder, executable, shortcut;
        private static string Text(string en, string de) =>
            CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "de" ? de : en;

        private Setup(string programs, string menu)
        {
            if (!Path.IsPathRooted(programs) || !Path.IsPathRooted(menu))
                throw new IOException(Text("User folders unavailable.", "Benutzerordner fehlen."));
            folder = Path.Combine(programs, App);
            executable = Path.Combine(folder, App + ".exe");
            shortcut = Path.Combine(menu, App + ".lnk");
        }

        private static void CheckPath(string path)
        {
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                throw new IOException(Text("Setup does not support redirected paths.",
                    "Das Setup unterstützt keine umgeleiteten Pfade."));
        }

        private static Stream Payload() =>
            Assembly.GetExecutingAssembly().GetManifestResourceStream(App + ".exe")
            ?? throw new InvalidDataException(Text("Missing payload.", "Programmdatei fehlt."));

        private static void Verify(string file)
        {
            using (var original = Payload())
            using (var copy = File.OpenRead(file))
            using (var hash = System.Security.Cryptography.SHA256.Create())
            {
                if (original.Length != copy.Length ||
                    !System.Linq.Enumerable.SequenceEqual(hash.ComputeHash(original), hash.ComputeHash(copy)))
                    throw new InvalidDataException(Text("Different file. Use the matching setup.",
                        "Abweichende Datei. Verwenden Sie das passende Setup."));
            }
        }

        private static IShellLinkW NewLink() =>
            (IShellLinkW)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("00021401-0000-0000-C000-000000000046")));

        private static IShellLinkW LoadLink(string path)
        {
            var link = NewLink();
            ((IPersistFile)link).Load(path, 0);
            return link;
        }

        private static string TargetPath(IShellLinkW link)
        {
            var path = new StringBuilder(1024);
            link.GetPath(path, path.Capacity, IntPtr.Zero, 0);
            return path.ToString();
        }

        private void Install()
        {
            string programs = Path.GetDirectoryName(folder);
            string menu = Path.GetDirectoryName(shortcut);
            Directory.CreateDirectory(programs);
            CheckPath(programs);
            Directory.CreateDirectory(folder);
            CheckPath(folder);
            Directory.CreateDirectory(menu);
            CheckPath(menu);
            string staging = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".tmp");
            string stagedLink = Path.Combine(menu, Guid.NewGuid().ToString("N") + ".lnk");
            try
            {
                using (var source = Payload())
                using (var output = new FileStream(staging, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    source.CopyTo(output);
                Verify(staging);
                var link = NewLink();
                try
                {
                    link.SetPath(executable);
                    link.SetWorkingDirectory(folder);
                    ((IPersistFile)link).Save(stagedLink, true);
                }
                finally { Marshal.FinalReleaseComObject(link); }
                File.Move(staging, executable);
                try { File.Move(stagedLink, shortcut); }
                catch
                {
                    Verify(executable);
                    File.Delete(executable);
                    throw;
                }
            }
            finally
            {
                File.Delete(staging);
                File.Delete(stagedLink);
            }
        }

        private void Remove()
        {
            CheckPath(Path.GetDirectoryName(folder));
            CheckPath(folder);
            CheckPath(executable);
            Verify(executable);
            bool removeLink = false;
            if (File.Exists(shortcut))
            {
                CheckPath(Path.GetDirectoryName(shortcut));
                CheckPath(shortcut);
                var link = LoadLink(shortcut);
                try { removeLink = string.Equals(TargetPath(link), executable, StringComparison.OrdinalIgnoreCase); }
                finally { Marshal.FinalReleaseComObject(link); }
            }
            File.Delete(executable);
            if (removeLink) File.Delete(shortcut);
            if (Directory.GetFileSystemEntries(folder).Length == 0)
                Directory.Delete(folder);
        }

        [STAThread]
        private static int Main()
        {
#if SETUP_TEST
            return Test();
#else
            try
            {
                if (new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator))
                    throw new InvalidOperationException(Text("Run setup without administrator rights.",
                        "Starten Sie das Setup ohne Administratorrechte."));
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                var setup = new Setup(Path.Combine(local, "Programs"),
                    Environment.GetFolderPath(Environment.SpecialFolder.Programs));
                bool remove = File.Exists(setup.executable);
                string prompt = remove
                    ? Text("Remove this version and its Start menu shortcut? Settings will stay.",
                        "Diese Version und ihren Startmenüeintrag entfernen? Einstellungen bleiben erhalten.")
                    : Text("Install for this user and add a Start menu shortcut? Keep this setup for removal.",
                        "Für diesen Benutzer installieren und im Startmenü eintragen? Setup zur Entfernung aufbewahren.");
                if (MessageBox.Show(prompt + "\n\n" + setup.executable, App, MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    return 2;
                if (remove) setup.Remove();
                else setup.Install();
                MessageBox.Show(remove ? Text("Removed.", "Entfernt.") : Text("Installed.", "Installiert."), App);
                return 0;
            }
            catch (Exception error)
            {
                MessageBox.Show(error.Message, App, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
#endif
        }

#if SETUP_TEST
        private static int Test()
        {
            string root = Path.Combine(Path.GetTempPath(), "Pilot Prüfstand " + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            string previousFolder = Path.Combine(root, "PreviousApp");
            string previousExecutable = Path.Combine(previousFolder, "PreviousApp.exe");
            string previousShortcut = Path.Combine(root, "PreviousApp.lnk");
            Directory.CreateDirectory(previousFolder);
            File.WriteAllText(previousExecutable, "previous");
            File.WriteAllText(previousShortcut, "previous shortcut");
            var setup = new Setup(root, root);
            var assembly = typeof(Setup).Assembly;
            if (assembly.GetCustomAttribute<AssemblyTitleAttribute>()?.Title != "Updatenheimer Setup" ||
                assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product != "Updatenheimer" ||
                assembly.GetName().Version.ToString() != "0.1.0.0" ||
                assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion != "0.1.0-preview.3") return 14;
            if (Path.GetFileName(setup.folder) != "Updatenheimer" ||
                Path.GetFileName(setup.executable) != "Updatenheimer.exe" ||
                Path.GetFileName(setup.shortcut) != "Updatenheimer.lnk") return 11;
            setup.Install();
            Verify(setup.executable);
            if (!File.Exists(setup.shortcut)) return 3;
            if (File.ReadAllText(previousExecutable) != "previous" ||
                File.ReadAllText(previousShortcut) != "previous shortcut") return 12;
            try { setup.Install(); return 4; } catch (IOException) { }
            File.AppendAllText(setup.executable, "changed");
            try { setup.Remove(); return 5; } catch (InvalidDataException) { }
            if (!File.Exists(setup.executable)) return 6;
            File.Delete(setup.executable);
            File.Delete(setup.shortcut);
            File.WriteAllText(setup.shortcut, "existing");
            try { setup.Install(); return 7; } catch (IOException) { }
            if (File.Exists(setup.executable) || File.ReadAllText(setup.shortcut) != "existing") return 8;
            File.Delete(setup.shortcut);
            setup.Install();
            using (File.OpenRead(setup.executable))
            {
                try { setup.Remove(); return 9; } catch (IOException) { }
            }
            if (!File.Exists(setup.shortcut)) return 10;
            setup.Remove();
            if (File.ReadAllText(previousExecutable) != "previous" ||
                File.ReadAllText(previousShortcut) != "previous shortcut") return 13;
            Directory.Delete(root, true);
            return 0;
        }
#endif
    }
}
