using System;
using System.IO;
using System.Windows.Forms;

namespace PrsfAutoType {
    internal static class WindowsEntryPoint {
        [STAThread]
        public static void Main() {
            try {
                string root = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "System");
                if (!File.Exists(Path.Combine(root, "data", "defaults.tsv"))) {
                    throw new FileNotFoundException("Missing System/data/defaults.tsv. Extract the entire ZIP before launching Warcraft-cod.");
                }
                Program.Run(root);
            } catch (Exception ex) {
                MessageBox.Show(ex.Message, "Warcraft-cod", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
