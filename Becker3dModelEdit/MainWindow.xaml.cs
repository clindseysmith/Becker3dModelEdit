using HoleCutter.Core;
//using IxMilia.Dxf.Entities;
using Microsoft.Win32;
using System;
using System.Globalization;
using System.IO;
using System.Numerics;
using System.Windows;

namespace Becker3dModelEdit
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            AppendLog("Ready.");
        }

        private void BrowseTopStl_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Select TOP STL",
                Filter = "STL files (*.stl)|*.stl|All files (*.*)|*.*",
                CheckFileExists = true
            };

            if (dlg.ShowDialog() == true)
            {
                TopStlPathText.Text = dlg.FileName;
                AppendLog($"Selected TOP STL: {dlg.FileName}");
            }
        }

        private void BrowseBottomStl_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Select BOTTOM STL",
                Filter = "STL files (*.stl)|*.stl|All files (*.*)|*.*",
                CheckFileExists = true
            };

            if (dlg.ShowDialog() == true)
            {
                BottomStlPathText.Text = dlg.FileName;
                AppendLog($"Selected BOTTOM STL: {dlg.FileName}");
            }
        }

        private void BrowseDxf_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Select shape file (DXF or DCM)",
                Filter = "Shape files (*.dxf;*.dcm)|*.dxf;*.dcm|DXF files (*.dxf)|*.dxf|DICOM RT Plan (*.dcm)|*.dcm|All files (*.*)|*.*",
                CheckFileExists = true
            };

            if (dlg.ShowDialog() == true)
            {
                DxfPathText.Text = dlg.FileName;
                AppendLog($"Selected DXF: {dlg.FileName}");
            }
        }

        private void RunCut_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                string topStlPath = TopStlPathText.Text.Trim();
                string bottomStlPath = BottomStlPathText.Text.Trim();
                string dxfPath = DxfPathText.Text.Trim();

                if (string.IsNullOrWhiteSpace(topStlPath) || !File.Exists(topStlPath))
                {
                    MessageBox.Show("Please select a valid TOP STL file.", "Missing Top STL");
                    return;
                }

                if (string.IsNullOrWhiteSpace(bottomStlPath) || !File.Exists(bottomStlPath))
                {
                    MessageBox.Show("Please select a valid BOTTOM STL file.", "Missing Bottom STL");
                    return;
                }

                if (string.IsNullOrWhiteSpace(dxfPath) || !File.Exists(dxfPath))
                {
                    MessageBox.Show("Please select a valid input DXF file.", "Missing DXF");
                    return;
                }

                // Suggest outputs in same folder as each input
                string defaultTopOut = Path.Combine(
                    Path.GetDirectoryName(topStlPath) ?? "",
                    Path.GetFileNameWithoutExtension(topStlPath) + "_cut.stl");

                string defaultBottomOut = Path.Combine(
                    Path.GetDirectoryName(bottomStlPath) ?? "",
                    Path.GetFileNameWithoutExtension(bottomStlPath) + "_sleeve.stl");

                // Save As for TOP
                var saveTopDlg = new SaveFileDialog
                {
                    Title = "Save TOP output STL as...",
                    Filter = "STL files (*.stl)|*.stl|All files (*.*)|*.*",
                    FileName = Path.GetFileName(defaultTopOut),
                    InitialDirectory = Path.GetDirectoryName(defaultTopOut)
                };

                if (saveTopDlg.ShowDialog() != true)
                {
                    AppendLog("Run cancelled (no TOP output chosen).");
                    return;
                }

                string topOutPath = saveTopDlg.FileName;

                // Save As for BOTTOM
                var saveBottomDlg = new SaveFileDialog
                {
                    Title = "Save BOTTOM output STL as...",
                    Filter = "STL files (*.stl)|*.stl|All files (*.*)|*.*",
                    FileName = Path.GetFileName(defaultBottomOut),
                    InitialDirectory = Path.GetDirectoryName(defaultBottomOut)
                };

                if (saveBottomDlg.ShowDialog() != true)
                {
                    AppendLog("Run cancelled (no BOTTOM output chosen).");
                    return;
                }

                string bottomOutPath = saveBottomDlg.FileName;

                var opts = new HoleCutterOptions
                {
                    AssumePreAligned = PreAlignedCheck.IsChecked == true,
                    ZMargin = 1.0,
                    DownDirection = (DownCombo.SelectedIndex == 1) ? DownAxisSign.MinusZ : DownAxisSign.PlusZ,
                    UserOffsetXY = new Vector2(ParseDouble(OffsetXText.Text), ParseDouble(OffsetYText.Text)),

                    SleeveWallMm = ParseDouble(SleeveWallText.Text),
                    SleeveHeightMm = ParseDouble(SleeveHeightText.Text)
                };

                if (opts.SleeveWallMm <= 0)
                {
                    MessageBox.Show("Sleeve wall thickness must be greater than 0.", "Invalid Sleeve Wall");
                    return;
                }

                if (opts.SleeveHeightMm <= 0)
                {
                    MessageBox.Show("Sleeve height must be greater than 0.", "Invalid Sleeve Height");
                    return;
                }

                RunButton.IsEnabled = false;

                AppendLog("Running assembly process...");
                AppendLog($"  TOP STL:    {topStlPath}");
                AppendLog($"  BOTTOM STL: {bottomStlPath}");
                AppendLog($"  DXF:        {dxfPath}");
                AppendLog($"  Prealigned: {opts.AssumePreAligned}");
                AppendLog($"  DownDir+Z:  {opts.DownDirection}");
                AppendLog($"  UserOffXY:  {opts.UserOffsetXY.ToString()}");
                AppendLog($"  Slv wall:   {opts.SleeveWallMm:0.###} mm");
                AppendLog($"  Slv height: {opts.SleeveHeightMm:0.###} mm");
                AppendLog($"  TOP OUT:    {topOutPath}");
                AppendLog($"  BOTTOM OUT: {bottomOutPath}");

                string? firstWarning = null;

                AssemblyPipeline.Process(
                    topStlPath, bottomStlPath, dxfPath,
                    topOutPath, bottomOutPath, opts,
                    msg =>
                    {
                        // log everything
                        AppendLog(msg);

                        // capture the first WARNING block to pop once
                        if (firstWarning == null && msg.StartsWith("WARNING:", StringComparison.OrdinalIgnoreCase))
                            firstWarning = msg;
                    });

                if (firstWarning != null)
                {
                    MessageBox.Show(
                        "Warning:\n\nThe DXF shape may not fit within the XY bounds of one or both models.\n\n" +
                        "Check the Status log for details.",
                        "DXF Fit Warning",
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
                
                var fiTop = new FileInfo(topOutPath);
                var fiBot = new FileInfo(bottomOutPath);

                AppendLog($"Done.");
                AppendLog($"  Wrote TOP:    {fiTop.Length} bytes");
                AppendLog($"  Wrote BOTTOM: {fiBot.Length} bytes");

                MessageBox.Show(
                    "Done!\n\nTOP:\n" + topOutPath + "\n\nBOTTOM:\n" + bottomOutPath,
                    "Success");
            }
            catch (Exception ex)
            {
                AppendLog("ERROR: " + ex.Message);
                AppendLog(ex.ToString());
                MessageBox.Show(ex.ToString(), "Error");
            }
            finally
            {
                RunButton.IsEnabled = true;
            }
        }

        private static float ParseDouble(string s)
        {
            if (float.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var v))
                return v;

            // Allow users to type using their locale decimal separator
            if (float.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.CurrentCulture, out v))
                return v;

            return 0f;
        }

        private void AppendLog(string msg)
        {
            LogText.AppendText($"[{DateTime.Now:HH:mm:ss}] {msg}{Environment.NewLine}");
            LogText.ScrollToEnd();
        }
    }
}
