using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security.Principal;
using System.Windows.Forms;

namespace Pilot.Packaging
{
    internal sealed class Setup
    {
        private const string App = "UpdatePilot";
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

        private static dynamic Link(string path)
        {
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
            return shell.CreateShortcut(path);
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
                dynamic link = Link(stagedLink);
                link.TargetPath = executable;
                link.WorkingDirectory = folder;
                link.Save();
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
                removeLink = string.Equals((string)Link(shortcut).TargetPath, executable, StringComparison.OrdinalIgnoreCase);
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
            var setup = new Setup(root, root);
            setup.Install();
            Verify(setup.executable);
            if (!File.Exists(setup.shortcut)) return 3;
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
            Directory.Delete(root);
            return 0;
        }
#endif
    }
}
