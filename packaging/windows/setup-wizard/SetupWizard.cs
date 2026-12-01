using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace PhotoEditorSetup
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main(string[] args)
        {
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string captureDir = null;
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "--capture-steps")
                    captureDir = args[i + 1];
            }

            using (var form = new SetupForm(captureDir))
            {
                Application.Run(form);
            }
        }
    }

    public class SetupForm : Form
    {
        private PrivateFontCollection _pfc = new PrivateFontCollection();
        private Font _uiFont;
        private Font _uiBoldFont;
        private Font _titleFont;
        private Font _smallFont;
        private Image _appIconImg;
        private Image _yukselLogoImg;

        private string _lang = "ug";
        private int _step = 0;
        private string _captureDir;

        // Header
        private Panel _headerPanel;
        private PictureBox _iconBox;
        private Label _lblAppTitle;
        private Label _lblAppSub;
        private Label _lblStepBadge;

        // Body & Footer
        private Panel _bodyPanel;
        private Panel _footerPanel;
        private Button _btnBack;
        private Button _btnNext;
        private Button _btnCancel;
        private Label _lblFooterCredit;

        // Step 0 (Logo + Credit + Language selector; no welcome paragraph)
        private PictureBox _yukselLogoBox;
        private Label _lblCreditMain;
        private Label _lblLangLabel;
        private ComboBox _cmbLang;

        // Step 1
        private Label _lblPathTitle;
        private TextBox _txtPath;
        private Button _btnBrowse;
        private CheckBox _chkDesktop;
        private CheckBox _chkStartMenu;
        private CheckBox _chkDefaultUg;

        // Step 2
        private Label _lblInstallStatus;
        private ProgressBar _progressBar;
        private Label _lblInstallDetail;

        // Step 3
        private Label _lblDoneTitle;
        private Label _lblDoneDesc;
        private CheckBox _chkLaunch;

        // Palette
        private static readonly Color BgDark = Color.FromArgb(24, 26, 32);
        private static readonly Color CardDark = Color.FromArgb(32, 35, 43);
        private static readonly Color AccentBlue = Color.FromArgb(47, 123, 245);
        private static readonly Color TextMain = Color.FromArgb(240, 242, 247);
        private static readonly Color TextDim = Color.FromArgb(165, 173, 190);
        private static readonly Color GoldAccent = Color.FromArgb(245, 198, 92);
        private static readonly Color BorderCol = Color.FromArgb(54, 59, 72);

        public SetupForm(string captureDir)
        {
            _captureDir = captureDir;
            LoadEmbeddedAssets();

            this.Text = "Photo Editor Setup";
            this.ClientSize = new Size(640, 440);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = BgDark;
            this.ForeColor = TextMain;

            try
            {
                this.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch { }

            BuildLayout();
            ApplyLanguage();
            ShowStep(0);

            if (!string.IsNullOrEmpty(_captureDir))
            {
                this.Shown += (s, e) => RunCaptureSequence();
            }
        }

        private void LoadEmbeddedAssets()
        {
            var asm = Assembly.GetExecutingAssembly();
            using (var stream = asm.GetManifestResourceStream("ukij.ttf"))
            {
                if (stream != null)
                {
                    byte[] data = new byte[stream.Length];
                    stream.Read(data, 0, data.Length);
                    IntPtr ptr = Marshal.AllocCoTaskMem(data.Length);
                    Marshal.Copy(data, 0, ptr, data.Length);
                    _pfc.AddMemoryFont(ptr, data.Length);
                    Marshal.FreeCoTaskMem(ptr);
                }
            }

            FontFamily ff = _pfc.Families.Length > 0 ? _pfc.Families[0] : FontFamily.GenericSansSerif;
            _uiFont = new Font(ff, 10.5f, FontStyle.Regular);
            _uiBoldFont = new Font(ff, 10.5f, FontStyle.Bold);
            _titleFont = new Font(ff, 15.0f, FontStyle.Bold);
            _smallFont = new Font(ff, 9.0f, FontStyle.Regular);

            using (var imgStream = asm.GetManifestResourceStream("appicon.png"))
            {
                if (imgStream != null)
                    _appIconImg = Image.FromStream(imgStream);
            }

            using (var logoStream = asm.GetManifestResourceStream("yuksel_logo.png"))
            {
                if (logoStream != null)
                    _yukselLogoImg = Image.FromStream(logoStream);
            }
        }

        private void BuildLayout()
        {
            _headerPanel = new Panel { Dock = DockStyle.Top, Height = 96, BackColor = CardDark };
            _headerPanel.Paint += (s, e) =>
            {
                using (var pen = new Pen(BorderCol, 1))
                    e.Graphics.DrawLine(pen, 0, _headerPanel.Height - 1, _headerPanel.Width, _headerPanel.Height - 1);
            };

            _iconBox = new PictureBox
            {
                Size = new Size(64, 64),
                Location = new Point(24, 16),
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = _appIconImg,
                BackColor = Color.Transparent
            };
            _lblAppTitle = new Label
            {
                AutoSize = true,
                Font = _titleFont,
                ForeColor = TextMain,
                Location = new Point(104, 18)
            };
            _lblAppSub = new Label
            {
                AutoSize = true,
                Font = _uiFont,
                ForeColor = TextDim,
                Location = new Point(104, 50)
            };
            _lblStepBadge = new Label
            {
                AutoSize = false,
                Size = new Size(110, 26),
                Location = new Point(510, 34),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = _smallFont,
                ForeColor = Color.White,
                BackColor = AccentBlue
            };

            _headerPanel.Controls.AddRange(new Control[] { _iconBox, _lblAppTitle, _lblAppSub, _lblStepBadge });

            _footerPanel = new Panel { Dock = DockStyle.Bottom, Height = 64, BackColor = CardDark };
            _footerPanel.Paint += (s, e) =>
            {
                using (var pen = new Pen(BorderCol, 1))
                    e.Graphics.DrawLine(pen, 0, 0, _footerPanel.Width, 0);
            };

            _btnCancel = MakeButton(110, 34, false);
            _btnBack = MakeButton(118, 34, false);
            _btnNext = MakeButton(132, 34, true);

            _lblFooterCredit = new Label
            {
                AutoSize = false,
                Size = new Size(208, 26),
                Location = new Point(138, 19),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font(_smallFont.FontFamily, 8.2f, FontStyle.Regular),
                ForeColor = TextDim,
                BackColor = Color.Transparent
            };

            _btnCancel.Click += (s, e) => this.Close();
            _btnBack.Click += (s, e) => { if (_step > 0 && _step < 2) ShowStep(_step - 1); };
            _btnNext.Click += OnNextClicked;

            _footerPanel.Controls.AddRange(new Control[] { _btnCancel, _lblFooterCredit, _btnBack, _btnNext });

            _bodyPanel = new Panel { Dock = DockStyle.Fill, BackColor = BgDark, Padding = new Padding(28, 18, 28, 16) };

            BuildStep0();
            BuildStep1();
            BuildStep2();
            BuildStep3();

            this.Controls.Add(_bodyPanel);
            this.Controls.Add(_footerPanel);
            this.Controls.Add(_headerPanel);
        }

        private Button MakeButton(int w, int h, bool primary)
        {
            var b = new Button
            {
                Size = new Size(w, h),
                FlatStyle = FlatStyle.Flat,
                Font = _uiBoldFont,
                Cursor = Cursors.Hand,
                BackColor = primary ? AccentBlue : Color.FromArgb(46, 50, 62),
                ForeColor = Color.White
            };
            b.FlatAppearance.BorderSize = primary ? 0 : 1;
            b.FlatAppearance.BorderColor = BorderCol;
            return b;
        }

        private void BuildStep0()
        {
            // Transparent Yuksel logo centered cleanly in Step 0
            _yukselLogoBox = new PictureBox
            {
                Size = new Size(210, 148),
                Location = new Point(215, 16),
                SizeMode = PictureBoxSizeMode.Zoom,
                Image = _yukselLogoImg,
                BackColor = Color.Transparent
            };

            // "تەييارلىغۇچى : يۈكسەل تېخنىكا گۇرۇپپىسى" directly beneath the transparent logo
            _lblCreditMain = new Label
            {
                AutoSize = false,
                Size = new Size(560, 30),
                Location = new Point(40, 172),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = _uiBoldFont,
                ForeColor = GoldAccent
            };

            _lblLangLabel = new Label
            {
                AutoSize = false,
                Size = new Size(240, 24),
                Location = new Point(200, 212),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = _smallFont,
                ForeColor = TextDim
            };

            _cmbLang = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(200, 238),
                Size = new Size(240, 32),
                Font = _uiFont,
                BackColor = CardDark,
                ForeColor = TextMain
            };
            _cmbLang.Items.AddRange(new object[] { "ئۇيغۇرچە (Uyghur)", "العربية (Arabic)", "English" });
            _cmbLang.SelectedIndex = 0;
            _cmbLang.SelectedIndexChanged += (s, e) =>
            {
                _lang = _cmbLang.SelectedIndex == 0 ? "ug" : (_cmbLang.SelectedIndex == 1 ? "ar" : "en");
                ApplyLanguage();
            };
        }

        private void BuildStep1()
        {
            _lblPathTitle = new Label { AutoSize = false, Size = new Size(570, 28), Location = new Point(32, 20), Font = _uiBoldFont, ForeColor = TextMain };
            _txtPath = new TextBox
            {
                Location = new Point(32, 54),
                Size = new Size(446, 28),
                Font = _smallFont,
                BackColor = CardDark,
                ForeColor = TextMain,
                BorderStyle = BorderStyle.FixedSingle,
                Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Photo Editor")
            };
            _btnBrowse = MakeButton(112, 28, false);
            _btnBrowse.Location = new Point(488, 53);
            _btnBrowse.Click += (s, e) =>
            {
                using (var fbd = new FolderBrowserDialog { SelectedPath = _txtPath.Text })
                {
                    if (fbd.ShowDialog() == DialogResult.OK)
                        _txtPath.Text = fbd.SelectedPath;
                }
            };

            _chkDesktop = new CheckBox { AutoSize = false, Size = new Size(570, 28), Location = new Point(32, 108), Checked = true, Font = _uiFont, ForeColor = TextMain };
            _chkStartMenu = new CheckBox { AutoSize = false, Size = new Size(570, 28), Location = new Point(32, 144), Checked = true, Font = _uiFont, ForeColor = TextMain };
            _chkDefaultUg = new CheckBox { AutoSize = false, Size = new Size(570, 28), Location = new Point(32, 180), Checked = true, Font = _uiFont, ForeColor = TextMain };
        }

        private void BuildStep2()
        {
            _lblInstallStatus = new Label { AutoSize = false, Size = new Size(570, 32), Location = new Point(32, 48), Font = _uiBoldFont, ForeColor = TextMain };
            _progressBar = new ProgressBar { Location = new Point(32, 92), Size = new Size(570, 26), Minimum = 0, Maximum = 100, Style = ProgressBarStyle.Continuous };
            _lblInstallDetail = new Label { AutoSize = false, Size = new Size(570, 30), Location = new Point(32, 132), Font = _smallFont, ForeColor = TextDim };
        }

        private void BuildStep3()
        {
            _lblDoneTitle = new Label { AutoSize = false, Size = new Size(570, 36), Location = new Point(32, 32), Font = _titleFont, ForeColor = Color.FromArgb(92, 224, 145) };
            _lblDoneDesc = new Label { AutoSize = false, Size = new Size(570, 72), Location = new Point(32, 78), Font = _uiFont, ForeColor = TextDim };
            _chkLaunch = new CheckBox { AutoSize = false, Size = new Size(570, 30), Location = new Point(32, 168), Checked = true, Font = _uiBoldFont, ForeColor = TextMain };
        }

        private void ApplyLanguage()
        {
            bool rtl = (_lang == "ug" || _lang == "ar");
            RightToLeft r2l = rtl ? RightToLeft.Yes : RightToLeft.No;
            this.RightToLeft = r2l;
            this.RightToLeftLayout = rtl;

            if (_lang == "ug")
            {
                this.Text = "Photo Editor قاچىلاش ئۇستىسى";
                _lblAppTitle.Text = "Photo Editor";
                _lblAppSub.Text = "كەسپىي تەسۋىر ۋە سۈرەت تەھرىرلىگۈچ (نەشرى 0.20.1)";
                _lblCreditMain.Text = "تەييارلىغۇچى : يۈكسەل تېخنىكا گۇرۇپپىسى";
                _lblFooterCredit.Text = "تەييارلىغۇچى : يۈكسەل تېخنىكا گۇرۇپپىسى";
                _lblLangLabel.Text = "قاچىلاش تىلىنى تاللاڭ:";
                _lblPathTitle.Text = "قاچىلاش قىسقۇچىنى تاللاڭ:";
                _btnBrowse.Text = "تەكشۈرۈش…";
                _chkDesktop.Text = "ئۈستەل يۈزىگە تېز بەلگە قۇرۇش (Desktop Shortcut)";
                _chkStartMenu.Text = "باشلاش تىزىملىكىگە قوشۇش (Start Menu)";
                _chkDefaultUg.Text = "دىتالنى كۆڭۈلدىكى ئۇيغۇرچە تىلدا تەڭشەش";
                _lblInstallStatus.Text = "ھۆججەتلەر قاچىلىنىۋاتىدۇ، سەل كۈتۈڭ…";
                _lblDoneTitle.Text = "قاچىلاش مۇۋەپپەقىيەتلىك تاماملاندى!";
                _lblDoneDesc.Text = "Photo Editor كومپيۇتېرىڭىزغا ئوڭۇشلۇق ئورنىتىلدى.\nئۈستەل يۈزى ياكى باشلاش تىزىملىكىدىن بىۋاسىتە قوزغىتىپ ئىشلىتەلەيسىز.";
                _chkLaunch.Text = "Photo Editor نى ھازىر قوزغىتىش";
                _btnBack.Text = "ئالدىنقى قەدەم";
                _btnCancel.Text = "بىكار قىلىش";
            }
            else if (_lang == "ar")
            {
                this.Text = "مثبّت Photo Editor";
                _lblAppTitle.Text = "Photo Editor";
                _lblAppSub.Text = "محرر الصور والتصميم الاحترافي (الإصدار 0.20.1)";
                _lblCreditMain.Text = "تەييارلىغۇچى : يۈكسەل تېخنىكا گۇرۇپپىسى";
                _lblFooterCredit.Text = "تەييارلىغۇچى : يۈكسەل تېخنىكا گۇرۇپپىسى";
                _lblLangLabel.Text = "اختر لغة المثبّت:";
                _lblPathTitle.Text = "اختر مجلد التثبيت:";
                _btnBrowse.Text = "استعراض…";
                _chkDesktop.Text = "إنشاء اختصار على سطح المكتب";
                _chkStartMenu.Text = "إضافة إلى قائمة ابدأ";
                _chkDefaultUg.Text = "بدء البرنامج بالواجهة العربية";
                _lblInstallStatus.Text = "جاري تثبيت الملفات، يرجى الانتظار…";
                _lblDoneTitle.Text = "اكتمل التثبيت بنجاح!";
                _lblDoneDesc.Text = "تم تثبيت Photo Editor على جهازك بنجاح.\nيمكنك تشغيله من سطح المكتب أو قائمة ابدأ.";
                _chkLaunch.Text = "تشغيل Photo Editor الآن";
                _btnBack.Text = "السابق";
                _btnCancel.Text = "إلغاء";
            }
            else
            {
                this.Text = "Photo Editor Setup";
                _lblAppTitle.Text = "Photo Editor";
                _lblAppSub.Text = "Professional Image & Photo Studio (v0.20.1)";
                _lblCreditMain.Text = "تەييارلىغۇچى : يۈكسەل تېخنىكا گۇرۇپپىسى";
                _lblFooterCredit.Text = "تەييارلىغۇچى : يۈكسەل تېخنىكا گۇرۇپپىسى";
                _lblLangLabel.Text = "Installer Language:";
                _lblPathTitle.Text = "Choose Install Location:";
                _btnBrowse.Text = "Browse…";
                _chkDesktop.Text = "Create a Desktop shortcut";
                _chkStartMenu.Text = "Add Start Menu shortcut";
                _chkDefaultUg.Text = "Set default UI language to English";
                _lblInstallStatus.Text = "Installing files, please wait…";
                _lblDoneTitle.Text = "Installation Complete!";
                _lblDoneDesc.Text = "Photo Editor has been installed on your computer.\nYou can now launch it from the Desktop or Start Menu.";
                _chkLaunch.Text = "Launch Photo Editor now";
                _btnBack.Text = "Back";
                _btnCancel.Text = "Cancel";
            }

            UpdateButtonsForStep();
        }

        private void UpdateButtonsForStep()
        {
            if (_lang == "ug")
                _lblStepBadge.Text = string.Format("قەدەم {0} / 4", _step + 1);
            else if (_lang == "ar")
                _lblStepBadge.Text = string.Format("الخطوة {0} / 4", _step + 1);
            else
                _lblStepBadge.Text = string.Format("Step {0} / 4", _step + 1);

            _btnBack.Visible = (_step == 1);
            _btnCancel.Visible = (_step < 2);
            _lblFooterCredit.Visible = (_step != 0);

            if (_step == 0)
                _btnNext.Text = _lang == "ug" ? "كېيىنكى قەدەم" : (_lang == "ar" ? "التالي" : "Next");
            else if (_step == 1)
                _btnNext.Text = _lang == "ug" ? "قاچىلاش" : (_lang == "ar" ? "تثبيت" : "Install");
            else if (_step == 3)
                _btnNext.Text = _lang == "ug" ? "تاماملاش" : (_lang == "ar" ? "إنهاء" : "Finish");

            _btnNext.Visible = (_step != 2);
            _btnNext.Enabled = (_step != 2);

            _btnNext.Location = new Point(480, 15);
            _btnBack.Location = new Point(352, 15);
            _btnCancel.Location = new Point(24, 15);
        }

        private void ShowStep(int step)
        {
            _step = step;
            _bodyPanel.Controls.Clear();
            if (step == 0)
            {
                _bodyPanel.Controls.AddRange(new Control[] { _yukselLogoBox, _lblCreditMain, _lblLangLabel, _cmbLang });
            }
            else if (step == 1)
            {
                _bodyPanel.Controls.AddRange(new Control[] { _lblPathTitle, _txtPath, _btnBrowse, _chkDesktop, _chkStartMenu, _chkDefaultUg });
            }
            else if (step == 2)
            {
                _bodyPanel.Controls.AddRange(new Control[] { _lblInstallStatus, _progressBar, _lblInstallDetail });
            }
            else if (step == 3)
            {
                _bodyPanel.Controls.AddRange(new Control[] { _lblDoneTitle, _lblDoneDesc, _chkLaunch });
            }
            UpdateButtonsForStep();
        }

        private void OnNextClicked(object sender, EventArgs e)
        {
            if (_step == 0)
            {
                ShowStep(1);
            }
            else if (_step == 1)
            {
                ShowStep(2);
                StartInstallThread();
            }
            else if (_step == 3)
            {
                if (_chkLaunch.Checked)
                {
                    string exe = Path.Combine(_txtPath.Text.Trim(), "Photo Editor.exe");
                    if (File.Exists(exe))
                    {
                        Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = _txtPath.Text.Trim() });
                    }
                }
                this.Close();
            }
        }

        private void StartInstallThread()
        {
            string targetDir = _txtPath.Text.Trim();
            bool createDesktop = _chkDesktop.Checked;
            bool createStart = _chkStartMenu.Checked;
            string prefLang = _chkDefaultUg.Checked ? (_lang == "ar" ? "ar" : (_lang == "en" ? "en" : "ug")) : "ug";

            Thread t = new Thread(() =>
            {
                try
                {
                    Directory.CreateDirectory(targetDir);
                    var asm = Assembly.GetExecutingAssembly();
                    using (var res = asm.GetManifestResourceStream("payload.zip"))
                    using (var zip = new ZipArchive(res, ZipArchiveMode.Read))
                    {
                        int total = zip.Entries.Count;
                        int done = 0;
                        foreach (var entry in zip.Entries)
                        {
                            if (string.IsNullOrEmpty(entry.Name)) continue;
                            string dest = Path.Combine(targetDir, entry.FullName.Replace('/', Path.DirectorySeparatorChar));
                            Directory.CreateDirectory(Path.GetDirectoryName(dest));
                            entry.ExtractToFile(dest, true);
                            done++;
                            int pct = Math.Min(85, (int)(done * 85.0 / Math.Max(1, total)));
                            this.BeginInvoke((Action)(() =>
                            {
                                _progressBar.Value = pct;
                                _lblInstallDetail.Text = entry.FullName;
                            }));
                        }
                    }

                    string dataDir = Path.Combine(targetDir, "PhotoCraftData");
                    Directory.CreateDirectory(dataDir);
                    File.WriteAllText(Path.Combine(dataDir, "preferences.json"), "{\"interface\":{\"language\":\"" + prefLang + "\"}}", Encoding.UTF8);

                    string installedExe = Path.Combine(targetDir, "Photo Editor.exe");

                    this.BeginInvoke((Action)(() => { _progressBar.Value = 92; _lblInstallDetail.Text = "Shortcuts & Registry..."; }));

                    if (createDesktop)
                    {
                        string desk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Photo Editor.lnk");
                        CreateShortcut(desk, installedExe, targetDir, "Photo Editor");
                    }
                    if (createStart)
                    {
                        string startDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Photo Editor");
                        Directory.CreateDirectory(startDir);
                        CreateShortcut(Path.Combine(startDir, "Photo Editor.lnk"), installedExe, targetDir, "Photo Editor");
                    }

                    string uninst = Path.Combine(targetDir, "Uninstall.cmd");
                    string cmdBody = "@echo off\r\n"
                        + "del /f /q \"%USERPROFILE%\\Desktop\\Photo Editor.lnk\" 2>nul\r\n"
                        + "rmdir /s /q \"%APPDATA%\\Microsoft\\Windows\\Start Menu\\Programs\\Photo Editor\" 2>nul\r\n"
                        + "reg delete \"HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\PhotoEditor\" /f 2>nul\r\n"
                        + "start /b cmd /c \"timeout /t 1 >nul & rmdir /s /q \\\"" + targetDir + "\\\"\"\r\n";
                    File.WriteAllText(uninst, cmdBody, Encoding.Default);

                    using (var key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\PhotoEditor"))
                    {
                        if (key != null)
                        {
                            key.SetValue("DisplayName", "Photo Editor");
                            key.SetValue("DisplayVersion", "0.20.1");
                            key.SetValue("DisplayIcon", installedExe + ",0");
                            key.SetValue("InstallLocation", targetDir);
                            key.SetValue("UninstallString", "\"" + uninst + "\"");
                            key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                            key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                        }
                    }

                    this.BeginInvoke((Action)(() =>
                    {
                        _progressBar.Value = 100;
                        ShowStep(3);
                    }));
                }
                catch (Exception ex)
                {
                    this.BeginInvoke((Action)(() =>
                    {
                        MessageBox.Show(ex.Message, "Install Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        ShowStep(1);
                    }));
                }
            });
            t.IsBackground = true;
            t.Start();
        }

        private static void CreateShortcut(string shortcutPath, string targetExe, string workingDir, string desc)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;
            object shell = Activator.CreateInstance(shellType);
            object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
            Type scType = shortcut.GetType();
            scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetExe });
            scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
            scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { targetExe + ",0" });
            scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { desc });
            scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
        }

        private void CaptureWindow(string name)
        {
            Directory.CreateDirectory(_captureDir);
            this.Refresh();
            Application.DoEvents();
            using (var bmp = new Bitmap(this.Width, this.Height))
            {
                this.DrawToBitmap(bmp, new Rectangle(0, 0, this.Width, this.Height));
                bmp.Save(Path.Combine(_captureDir, name), System.Drawing.Imaging.ImageFormat.Png);
            }
        }

        private void RunCaptureSequence()
        {
            Application.DoEvents();
            CaptureWindow("wizard_step1_welcome.png");
            ShowStep(1);
            Application.DoEvents();
            CaptureWindow("wizard_step2_location.png");
            ShowStep(2);
            _progressBar.Value = 68;
            _lblInstallDetail.Text = "Photo Editor.exe";
            Application.DoEvents();
            CaptureWindow("wizard_step3_installing.png");
            ShowStep(3);
            Application.DoEvents();
            CaptureWindow("wizard_step4_finish.png");
            this.Close();
        }
    }
}
