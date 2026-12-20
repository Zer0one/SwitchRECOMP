// Portable adaptation of edremix's AobRecompLauncher.cs, release 1.2.8.
// Modified 2026-12-20 for an already prepared, colocated SwitchRecomp game.
// AGPL-3.0, see LICENSE.txt and NOTICE.txt in the release root.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;
using System.Globalization;
[assembly: AssemblyTitle("Art of Balance Launcher")]
[assembly: AssemblyDescription("Portable settings and launcher for Art of Balance")]
[assembly: AssemblyProduct("Art of Balance")]
[assembly: AssemblyVersion("1.1.0.0")]

internal static class AobRecompLauncher
{
    private const string CodeFile = "Art of Balance_code.dll";
    private const string DataFolder = "Art of Balance_data";
    private const string RuntimeFile = "Art of Balance.exe";
    private static readonly string Root = AppDomain.CurrentDomain.BaseDirectory;
    private static readonly string Ini = Path.Combine(Root, Path.ChangeExtension(RuntimeFile, ".ini"));
    private static readonly Color Ink = Color.FromArgb(43, 32, 24);
    private static readonly Color Gold = Color.FromArgb(255, 197, 50);
    private static readonly Color Paper = Color.FromArgb(249, 246, 239);
    private static readonly Color Subtle = Color.FromArgb(104, 91, 77);
    private static readonly Color White = Color.White;

    [STAThread]
    private static int Main(string[] args)
    {
        bool direct = Array.IndexOf(args, "--play") >= 0;
        try
        {
            var passthrough = new StringBuilder();
            foreach (string arg in args)
            {
                if (arg == "--play") continue;
                if (arg.StartsWith("--", StringComparison.Ordinal)) AppendArg(passthrough, arg);
            }
            if (!File.Exists(Path.Combine(Root, RuntimeFile)) ||
                !File.Exists(Path.Combine(Root, CodeFile)) ||
                !Directory.Exists(Path.Combine(Root, DataFolder, "romfs")) ||
                !File.Exists(Path.Combine(Root, DataFolder, "exefs", "main.npdm")))
                throw new FileNotFoundException("Extract the entire ZIP into one writable folder. Keep the launcher beside Art of Balance.exe, the code DLL and the data folder.");
            if (!direct)
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                if (!RunStandaloneWizard()) return 0;
            }
            return Play(passthrough.ToString());
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.ToString());
            if (!direct) MessageBox.Show(ex.Message, "Could Not Start Art of Balance", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    private sealed class Choice
    {
        public string Value, Label;
        public Choice(string value, string label) { Value = value; Label = label; }
        public override string ToString() { return Label; }
    }

    // SwitchRecomp rewrites the INI into sections when it starts. It resolves
    // options by key across all sections and the last assignment wins.
    private sealed class Options
    {
        private readonly Dictionary<string, ComboBox> boxes = new Dictionary<string, ComboBox>();
        private readonly Dictionary<string, int> lines = new Dictionary<string, int>();
        private readonly string[] content;
        private readonly string initial;
        public Options()
        {
            if (!File.Exists(Ini)) throw new FileNotFoundException("Art of Balance.ini is missing. Restore it from the Profiles folder.");
            initial = File.ReadAllText(Ini);
            content = initial.Replace("\r\n", "\n").Split('\n');
            for (int i = 0; i < content.Length; i++)
            {
                int pos = content[i].IndexOf('=');
                if (pos > 0) lines[content[i].Substring(0,pos).Trim()] = i;
            }
        }
        public void Add(Panel parent, int row, string label, string key, string options)
        {
            int y = 46 + 44 * row;
            TextAt(parent, label, 16, y, 143, 28, 10, FontStyle.Regular, Ink);
            var box = new ComboBox { Name=key, AccessibleName=label, Left=160, Top=y+1, Width=158,
                BackColor=Paper, ForeColor=Ink, DropDownStyle=ComboBoxStyle.DropDownList,
                FlatStyle=FlatStyle.Standard, IntegralHeight=true, MaxDropDownItems=12 };
            boxes.Add(key, box);
            foreach (string opt in options.Split('|'))
            {
                string[] item = opt.Split('=');
                box.Items.Add(new Choice(item[0],item[1]));
            }
            int n;
            if (lines.TryGetValue(key,out n))
            {
                string value = content[n].Substring(content[n].IndexOf('=')+1).Trim();
                Select(key, value);
            }
            else box.SelectedIndex = 0;
            parent.Controls.Add(box);
        }
        public string Get(string key) { return ((Choice)boxes[key].SelectedItem).Value; }
        public void Select(string key, string value)
        {
            ComboBox b = boxes[key];
            for (int i=0; i < b.Items.Count; i++)
            {
                var opt = (Choice)b.Items[i];
                decimal a, c;
                if (opt.Value == value ||
                    (decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out a) &&
                     decimal.TryParse(opt.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out c) && a==c))
                { b.SelectedIndex=i; return; }
            }
            b.SelectedIndex = b.Items.Add(new Choice(value, value + " (Custom)"));
        }
        public void Save()
        {
            if (File.ReadAllText(Ini) != initial)
                throw new IOException("Settings changed while this window was open. Reopen the launcher to load them.");
            var updated = new List<string>(content);
            foreach (var pair in boxes)
            {
                string entry = pair.Key + "=" + Get(pair.Key);
                int i;
                if (lines.TryGetValue(pair.Key,out i)) updated[i]=entry;
                else updated.Add(entry);
            }
            string text = String.Join("\r\n", updated.ToArray());
            if (text == initial) return;
            string temp = Ini+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                File.WriteAllText(temp,text,new UTF8Encoding(false));
                File.Replace(temp,Ini,null);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }

    private static Label TextAt(Control parent, string text, int x, int y, int w, int h,
                                float size, FontStyle style, Color color)
    {
        var label = new Label { Left=x, Top=y, Width=w, Height=h, Text=text, ForeColor=color,
            Font=new Font("Segoe UI",size,style), TextAlign=ContentAlignment.MiddleLeft, UseMnemonic=false };
        parent.Controls.Add(label);
        return label;
    }

    private static Button ActionButton(Control parent, string name, string caption, int x, int y, int width, bool main)
    {
        var button = new Button { Name=name, Left=x, Top=y, Width=width, Height=36, Text=caption,
            Font=new Font("Segoe UI",10f,FontStyle.Bold), FlatStyle=FlatStyle.Flat,
            BackColor=main ? Gold : White, ForeColor=Ink, UseVisualStyleBackColor=false };
        button.FlatAppearance.BorderColor=Color.FromArgb(216,207,193);
        button.FlatAppearance.BorderSize=main ? 0 : 1;
        button.FlatAppearance.MouseOverBackColor=main ? Color.FromArgb(255,213,101) : Color.FromArgb(250,237,204);
        parent.Controls.Add(button);
        return button;
    }

    private static Panel Section(Form form, string name, int x, int height)
    {
        var panel = new Panel { Left=x, Top=151, Width=334, Height=height, BackColor=White };
        form.Controls.Add(panel);
        TextAt(panel,name,16,8,296,29,11,FontStyle.Bold,Ink);
        panel.Controls.Add(new Panel {Left=16,Top=38,Width=302,Height=1,BackColor=Paper});
        return panel;
    }

    private static bool RunStandaloneWizard()
    {
        var settings = new Options();
        using (var form = new Form
        {
            Text = "Art of Balance Launcher", Name="launcher",
            ClientSize = new Size(732, 539),
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = true,
            StartPosition = FormStartPosition.CenterScreen,
            BackColor = Paper,
            ForeColor = Ink,
            Font = new Font("Segoe UI", 10f)
        })
        {
            try { form.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            var header = new Panel { Dock=DockStyle.Top, Height=84, BackColor=Color.FromArgb(57,37,21) };
            form.Controls.Add(header);
            if (form.Icon != null)
                header.Controls.Add(new PictureBox {Left=24, Top=16, Width=52, Height=52,
                    SizeMode=PictureBoxSizeMode.Zoom, Image=new Icon(form.Icon,52,52).ToBitmap()});
            TextAt(header,"Art of Balance",87,9,425,39,19,FontStyle.Bold,Gold);
            TextAt(header,"SwitchRecomp by MZ Labs   ·   Launcher by edremix",89,46,514,24,9,FontStyle.Regular,Color.FromArgb(230,214,190));
            TextAt(header,"VERSION  1.1",606,26,116,32,10,FontStyle.Bold,White);
            TextAt(form,"Quick Presets",24,99,129,36,10,FontStyle.Bold,Ink);
            var p60=ActionButton(form,"vk60","Vulkan  60%",158,99,174,false);
            var p80=ActionButton(form,"vk80","Vulkan  80%",345,99,174,false);
            var gl=ActionButton(form,"gl60","OpenGL  60%",532,99,176,false);

            var video=Section(form,"Display & Graphics",24,364);
            settings.Add(video,0,"Renderer","renderer","vulkan_native=Vulkan|opengl=OpenGL");
            settings.Add(video,1,"Internal Scale","resolution","0.6=60%|0.5=50%|0.75=75%|0.8=80%|1=100%|1.25=125%|1.5=150%|2=200%");
            settings.Add(video,2,"Screen Mode","fullscreen","0=Windowed|1=Fullscreen");
            settings.Add(video,3,"Console Mode","docked","0=Handheld|1=Docked");
            settings.Add(video,4,"Frame Limit","fps_limit","1=60 FPS|30=30 FPS|0=Unlimited");
            settings.Add(video,5,"Force VSync","forced_vsync","0=Off|1=On");
            settings.Add(video,6,"FPS Counter (F2)","show_fps","0=Off|1=On");

            var game=Section(form,"Game & Audio",374,312);
            settings.Add(game,0,"Game Language","language","1=English (US)|12=English (UK)|4=Italiano|2=Français|3=Deutsch|5=Español|0=Japanese");
            settings.Add(game,1,"Shadows","shadows","1=On|0=Off");
            settings.Add(game,2,"Music Volume","aob_music_volume","0.45=45%|0=Off|0.1=10%|0.25=25%|0.5=50%|0.75=75%|1=100%");
            settings.Add(game,3,"Audio Slowdown","audio_slowdown","1=On|0=Off");
            settings.Add(game,4,"Right Stick","mouse_right_stick","0=I J K L keys|1=Mouse");
            settings.Add(game,5,"Mouse Sensitivity","mouse_sensitivity","1.00=100%|0.5=50%|0.75=75%|1.25=125%|1.5=150%|2=200%|3=300%");

            Action<string,string> preset = delegate(string renderer,string scale) {
                settings.Select("renderer",renderer);
                settings.Select("resolution",scale);
                settings.Select("docked","0");
            };
            p60.Click += delegate {preset("vulkan_native","0.6");};
            p80.Click += delegate {preset("vulkan_native","0.8");};
            gl.Click += delegate {preset("opengl","0.6");};
            Action mark = delegate {
                foreach (Button b in new Button[] {p60,p80,gl})
                {
                    bool active = settings.Get("docked")=="0" &&
                        settings.Get("renderer")==(b==gl ? "opengl":"vulkan_native") &&
                        settings.Get("resolution")==(b==p80 ? "0.8":"0.6");
                    b.BackColor=active ? Color.FromArgb(255,230,165) : White;
                    b.FlatAppearance.BorderColor=active ? Color.FromArgb(191,137,15) : Color.FromArgb(216,207,193);
                }
            };
            foreach (Control c in video.Controls)
                if (c is ComboBox) ((ComboBox)c).SelectedIndexChanged += delegate {mark();};
            mark();

            var cancel=ActionButton(form,"cancel","Cancel",374,479,89,false);
            var save=ActionButton(form,"save","Save",473,479,82,false);
            var play=ActionButton(form,"play","Save & Play",565,479,143,true);
            play.UseMnemonic=false;
            cancel.DialogResult=DialogResult.Cancel;
            form.CancelButton=cancel;
            form.AcceptButton=play;
            EventHandler apply=delegate(object sender,EventArgs e) {
                try
                {
                    settings.Save();
                    form.DialogResult=sender == play ? DialogResult.OK : DialogResult.No;
                }
                catch(Exception ex)
                {
                    MessageBox.Show(form,ex.Message,"Could Not Save Settings",MessageBoxButtons.OK,MessageBoxIcon.Error);
                }
            };
            save.Click+=apply;
            play.Click+=apply;
            form.Shown+=delegate {play.Focus();};
            return form.ShowDialog()==DialogResult.OK;
        }
    }

    private static int Play(string extraArgs)
    {
        // Use the prepared files beside this executable instead of copying them to AppData.
        string target = Root;
        string runtime = Path.Combine(target, RuntimeFile);

        var args = new StringBuilder();
        if (!String.IsNullOrEmpty(extraArgs)) args.Append(" ").Append(extraArgs);
        var start = new ProcessStartInfo(runtime, args.ToString());
        start.WorkingDirectory = target;
        start.UseShellExecute = false;
        using (Process child = Process.Start(start))
        {
            child.WaitForExit();
            return child.ExitCode;
        }
    }

    private static void AppendArg(StringBuilder target, string value)
    {
        if (target.Length > 0) target.Append(' ');
        target.Append('"');
        int backslashes = 0;
        foreach (char ch in value)
        {
            if (ch == '\\')
            {
                backslashes++;
                continue;
            }
            if (ch == '"')
            {
                target.Append('\\', backslashes * 2 + 1).Append('"');
                backslashes = 0;
                continue;
            }
            if (backslashes > 0)
            {
                target.Append('\\', backslashes);
                backslashes = 0;
            }
            target.Append(ch);
        }
        target.Append('\\', backslashes * 2).Append('"');
    }
}
