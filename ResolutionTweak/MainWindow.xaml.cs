using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;

namespace ResolutionTweak
{
    public partial class MainWindow : Window
    {
        private List<MonitorInfo> monitors = new List<MonitorInfo>();
        private MonitorInfo currentMonitor;
        private DispatcherTimer testTimer;
        private ResolutionInfo originalResolution;
        private bool isTestMode = false;

        public MainWindow()
        {
            InitializeComponent();
            
            // Check for CLI arguments
            string[] args = Environment.GetCommandLineArgs();
            if (args.Length > 1 && args[1].ToLower() == "--debug-resolution")
            {
                DebugResolutionDetection();
                Application.Current.Shutdown();
                return;
            }
            
            InitializeApplication();
            
            // Subscribe to screen size changes
            SystemEvents.DisplaySettingsChanged += SystemEvents_DisplaySettingsChanged;
        }

        private void DebugResolutionDetection()
        {
            // Allocate a console window for debug output
            AllocConsole();
            
            Console.WriteLine("=== RESOLUTION DEBUG MODE ===");
            Console.WriteLine("Testing resolution detection...");
            Console.WriteLine();
            
            try
            {
                // Test direct monitor device names
                Console.WriteLine("1. Testing known monitor device names...");
                string[] deviceNames = { "\\\\.\\DISPLAY1", "\\\\.\\DISPLAY2", "\\\\.\\DISPLAY3", null };
                
                foreach (var deviceName in deviceNames)
                {
                    string displayName = deviceName ?? "Primary Monitor (null)";
                    Console.WriteLine($"   Testing device: {displayName}");
                    
                    // Test GetCurrentResolution for each device
                    Console.WriteLine($"2. Testing GetCurrentResolution for {displayName}...");
                    var currentRes = GetCurrentResolution(deviceName);
                    
                    if (currentRes != null)
                    {
                        Console.WriteLine($"   SUCCESS: {currentRes.Width} x {currentRes.Height} @ {currentRes.RefreshRate}Hz ({currentRes.ColorDepth}-bit)");
                        
                        // Test GetSupportedResolutions if current resolution works
                        Console.WriteLine($"3. Testing GetSupportedResolutions for {displayName}...");
                        var supportedRes = GetSupportedResolutions(deviceName);
                        Console.WriteLine($"   Found {supportedRes?.Count ?? 0} supported resolutions");
                        
                        if (supportedRes != null && supportedRes.Count > 0)
                        {
                            Console.WriteLine("   First 5 resolutions:");
                            for (int j = 0; j < Math.Min(5, supportedRes.Count); j++)
                            {
                                var res = supportedRes[j];
                                Console.WriteLine($"     {res.Width} x {res.Height} @ {res.RefreshRate}Hz ({res.ColorDepth}-bit)");
                            }
                        }
                        Console.WriteLine();
                    }
                    else
                    {
                        Console.WriteLine($"   FAILED: GetCurrentResolution returned null");
                    }
                    Console.WriteLine("==========================================");
                    Console.WriteLine();
                }
                
                Console.WriteLine("=== DEBUG COMPLETE ===");
                Console.WriteLine("Press any key to exit...");
                Console.ReadKey();
                FreeConsole();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"ERROR in debug mode: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
                Console.WriteLine("Press any key to exit...");
                Console.ReadKey();
                FreeConsole();
            }
        }

        private void InitializeApplication()
        {
            try
            {
                // Set up test timer
                testTimer = new DispatcherTimer();
                testTimer.Interval = TimeSpan.FromSeconds(15);
                testTimer.Tick += TestTimer_Tick;

                // Set up text change handlers for aspect ratio calculation
                WidthTextBox.TextChanged += ResolutionTextBox_TextChanged;
                HeightTextBox.TextChanged += ResolutionTextBox_TextChanged;
                
                // Set initial status
                UpdateStatus("Initializing application...");
                
                // Load monitors
                LoadMonitors();
                
                UpdateStatus("Application initialized successfully");
            }
            catch (Exception ex)
            {
                UpdateStatus($"Initialization error: {ex.Message}");
                MessageBox.Show($"Failed to initialize application: {ex.Message}\n\nThe application may not function properly.", 
                              "Initialization Error", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void LoadMonitors()
        {
            try
            {
                monitors.Clear();
                MonitorComboBox.Items.Clear();

                // Use a more reliable method to detect monitors
                // For now, we'll create a default monitor entry
                var defaultMonitor = new MonitorInfo
                {
                    DeviceName = "\\\\.\\DISPLAY1",
                    Handle = IntPtr.Zero,
                    Bounds = new RECT { left = 0, top = 0, right = 1920, bottom = 1080 }
                };
                
                monitors.Add(defaultMonitor);
                MonitorComboBox.Items.Add(defaultMonitor);

                // Try to detect additional monitors if available
                try
                {
                    // Check for multiple display adapters
                    var deviceNames = new[] { "\\\\.\\DISPLAY1", "\\\\.\\DISPLAY2", "\\\\.\\DISPLAY3" };
                    
                    foreach (var deviceName in deviceNames)
                    {
                        if (deviceName != "\\\\.\\DISPLAY1") // Skip the first one we already added
                        {
                            var devMode = new DEVMODE();
                            devMode.dmSize = (ushort)Marshal.SizeOf(devMode);
                            
                            if (EnumDisplaySettings(deviceName, 0, ref devMode))
                            {
                                var additionalMonitor = new MonitorInfo
                                {
                                    DeviceName = deviceName,
                                    Handle = IntPtr.Zero,
                                    Bounds = new RECT { left = 0, top = 0, right = (int)devMode.dmPelsWidth, bottom = (int)devMode.dmPelsHeight }
                                };
                                
                                monitors.Add(additionalMonitor);
                                MonitorComboBox.Items.Add(additionalMonitor);
                            }
                        }
                    }
                }
                catch
                {
                    // If additional monitor detection fails, continue with the default
                }

                if (monitors.Count > 0)
                {
                    MonitorComboBox.SelectedIndex = 0;
                    UpdateStatus($"Found {monitors.Count} monitor(s)");
                }
                else
                {
                    UpdateStatus("No monitors detected");
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"Error loading monitors: {ex.Message}");
                MessageBox.Show($"Failed to load monitors: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void MonitorComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (MonitorComboBox.SelectedItem is MonitorInfo monitor)
                {
                    currentMonitor = monitor;
                    LoadMonitorInformation();
                    UpdateStatus($"Selected monitor: {monitor.DeviceName}");
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"Error changing monitor selection: {ex.Message}");
            }
        }

        private void LoadMonitorInformation()
        {
            if (currentMonitor == null) return;

            try
            {
                UpdateStatus("Loading monitor information...");
                
                // Get current resolution
                var currentRes = GetCurrentResolution(currentMonitor.DeviceName);
                CurrentResolutionText.Text = currentRes != null 
                    ? $"{currentRes.Width} × {currentRes.Height} @ {currentRes.RefreshRate}Hz ({currentRes.ColorDepth}-bit)"
                    : "Not available";

                // Store original resolution for recovery
                originalResolution = currentRes;

                // Get monitor details
                var details = GetMonitorDetails(currentMonitor.DeviceName);
                MonitorDetailsText.Text = details;

                // Load supported resolutions
                LoadSupportedResolutions(currentMonitor.DeviceName);

                // Update custom resolution fields with current values
                if (currentRes != null)
                {
                    SetCustomFieldsFromResolution(currentRes);
                    UpdateStatus($"Monitor information loaded: {currentRes.Width}×{currentRes.Height} @ {currentRes.RefreshRate}Hz");
                }
                else
                {
                    // Set default values if current resolution is not available
                    SetCustomFieldsFromResolution(new ResolutionInfo { Width = 1920, Height = 1080, RefreshRate = 60, ColorDepth = 32 });
                    UpdateStatus("Monitor information loaded (using default resolution values)");
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"Error loading monitor information: {ex.Message}");
                CurrentResolutionText.Text = "Error loading information";
                MonitorDetailsText.Text = "Failed to load monitor details";
            }
        }

        private void SetCustomFieldsFromResolution(ResolutionInfo resolution)
        {
            try
            {
                // Force UI thread execution and clear/set values explicitly
                Dispatcher.Invoke(() =>
                {
                    WidthTextBox.Clear();
                    WidthTextBox.Text = resolution.Width.ToString();
                    WidthTextBox.UpdateLayout();
                    
                    HeightTextBox.Clear();
                    HeightTextBox.Text = resolution.Height.ToString();
                    HeightTextBox.UpdateLayout();
                    
                    RefreshRateTextBox.Clear();
                    RefreshRateTextBox.Text = resolution.RefreshRate.ToString();
                    RefreshRateTextBox.UpdateLayout();
                    
                    ColorDepthComboBox.SelectedIndex = resolution.ColorDepth == 32 ? 0 : resolution.ColorDepth == 24 ? 1 : 2;
                    
                    UpdateAspectRatio();
                });
                
                UpdateStatus($"Custom fields updated: {resolution.Width}×{resolution.Height} @ {resolution.RefreshRate}Hz");
            }
            catch (Exception ex)
            {
                UpdateStatus($"Error setting custom fields: {ex.Message}");
            }
        }

        private void LoadSupportedResolutions(string deviceName)
        {
            try
            {
                SupportedResolutionsList.Items.Clear();
                var resolutions = GetSupportedResolutions(deviceName);
                
                if (resolutions != null && resolutions.Count > 0)
                {
                    // Get current monitor's native resolution for comparison
                    var currentRes = GetCurrentResolution(deviceName);
                    var nativeAspectRatio = currentRes != null ? GetAspectRatio(currentRes.Width, currentRes.Height) : "16:9";
                    
                    // Find the best resolution for this monitor
                    var bestResolution = FindBestResolution(resolutions, currentRes);
                    
                    foreach (var res in resolutions.OrderByDescending(r => r.Width * r.Height))
                    {
                        var resAspectRatio = GetAspectRatio(res.Width, res.Height);
                        var canFillScreen = CanFillScreen(res.Width, res.Height, currentRes?.Width ?? 1920, currentRes?.Height ?? 1080);
                        var isBest = bestResolution != null && res.Width == bestResolution.Width && res.Height == bestResolution.Height;
                        
                        var displayText = $"{res.Width} × {res.Height} @ {res.RefreshRate}Hz";
                        if (canFillScreen)
                        {
                            displayText += " ✓ Full Screen";
                            if (isBest)
                            {
                                displayText += " ★ RECOMMENDED";
                            }
                        }
                        else
                        {
                            displayText += " ⚠ Partial Fill";
                        }
                        
                        // Create a custom item that contains both display text and resolution data
                        var listItem = new ResolutionListItem
                        {
                            DisplayText = displayText,
                            Resolution = res
                        };
                        
                        SupportedResolutionsList.Items.Add(listItem);
                    }

                    UpdateStatus($"Loaded {resolutions.Count} supported resolutions (✓ = Full Screen, ⚠ = Partial Fill, ★ = Recommended)");
                }
                else
                {
                    SupportedResolutionsList.Items.Add("No supported resolutions found");
                    UpdateStatus("No supported resolutions detected");
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"Error loading supported resolutions: {ex.Message}");
                SupportedResolutionsList.Items.Add("Error loading resolutions");
            }
        }

        private void ResolutionTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            try
            {
                UpdateAspectRatio();
            }
            catch (Exception ex)
            {
                #if DEBUG
                Console.WriteLine($"Text change error: {ex.Message}");
                #endif
            }
        }

        private void UpdateAspectRatio()
        {
            try
            {
                if (int.TryParse(WidthTextBox.Text, out int width) && 
                    int.TryParse(HeightTextBox.Text, out int height) && 
                    width > 0 && height > 0)
                {
                    var gcd = GetGreatestCommonDivisor(width, height);
                    if (gcd > 0)
                    {
                        var aspectRatio = $"{width / gcd}:{height / gcd}";
                        AspectRatioText.Text = aspectRatio;
                        
                        // Check if this resolution can fill the screen
                        if (currentMonitor != null && originalResolution != null)
                        {
                            var canFill = CanFillScreen(width, height, originalResolution.Width, originalResolution.Height);
                            var screenFillText = canFill ? "✓ Full Screen" : "⚠ Partial Fill";
                            AspectRatioText.Text += $" ({screenFillText})";
                        }
                    }
                    else
                    {
                        AspectRatioText.Text = "Invalid";
                    }
                }
                else
                {
                    AspectRatioText.Text = "Invalid";
                }
            }
            catch (Exception ex)
            {
                AspectRatioText.Text = "Error";
                #if DEBUG
                Console.WriteLine($"Aspect ratio calculation error: {ex.Message}");
                #endif
            }
        }

        private int GetGreatestCommonDivisor(int a, int b)
        {
            try
            {
                if (a <= 0 || b <= 0)
                    return 0;
                
                while (b != 0)
                {
                    int temp = b;
                    b = a % b;
                    a = temp;
                }
                return a;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"GCD calculation error: {ex.Message}");
                return 0;
            }
        }

        private void PresetButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (sender is Button button && button.Tag is string tag)
                {
                    var parts = tag.Split(',');
                    if (parts.Length == 3 && 
                        int.TryParse(parts[0], out int width) &&
                        int.TryParse(parts[1], out int height) &&
                        int.TryParse(parts[2], out int refreshRate))
                    {
                        WidthTextBox.Text = width.ToString();
                        HeightTextBox.Text = height.ToString();
                        RefreshRateTextBox.Text = refreshRate.ToString();
                        UpdateStatus($"Applied preset: {width}×{height} @ {refreshRate}Hz");
                    }
                    else
                    {
                        UpdateStatus("Invalid preset format");
                    }
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"Error applying preset: {ex.Message}");
            }
        }

        private void TestButton_Click(object sender, RoutedEventArgs e)
        {
            if (currentMonitor == null)
            {
                MessageBox.Show("Please select a monitor first.", "No Monitor Selected", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!ValidateResolutionInputs())
                return;

            try
            {
                var resolution = GetResolutionFromInputs();
                
                // Test the resolution first
                if (TestResolution(currentMonitor.DeviceName, resolution))
                {
                    var result = MessageBox.Show($"Resolution {resolution.Width}×{resolution.Height} @ {resolution.RefreshRate}Hz will be applied for 15 seconds.\n\nClick 'OK' to confirm or 'Cancel' to abort.", 
                                              "Test Resolution", MessageBoxButton.OKCancel, MessageBoxImage.Information);
                    
                    if (result == MessageBoxResult.OK)
                    {
                        // Apply the resolution temporarily
                        if (ApplyResolution(currentMonitor.DeviceName, resolution))
                        {
                            isTestMode = true;
                            testTimer.Start();
                            TestButton.IsEnabled = false;
                            ApplyButton.IsEnabled = false;
                            UpdateStatus($"Testing resolution: {resolution.Width}×{resolution.Height} @ {resolution.RefreshRate}Hz (15 seconds)");
                        }
                        else
                        {
                            MessageBox.Show("Failed to apply test resolution. The resolution may not be supported by your monitor or graphics card.", 
                                          "Test Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to test resolution: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void TestTimer_Tick(object sender, EventArgs e)
        {
            try
            {
                testTimer.Stop();
                RestoreOriginalResolution();
                isTestMode = false;
                TestButton.IsEnabled = true;
                ApplyButton.IsEnabled = true;
                UpdateStatus("Test completed - restored original resolution");
            }
            catch (Exception ex)
            {
                UpdateStatus($"Error during test completion: {ex.Message}");
                // Ensure buttons are re-enabled even if restoration fails
                isTestMode = false;
                TestButton.IsEnabled = true;
                ApplyButton.IsEnabled = true;
            }
        }

        private void ApplyButton_Click(object sender, RoutedEventArgs e)
        {
            if (currentMonitor == null)
            {
                MessageBox.Show("Please select a monitor first.", "No Monitor Selected", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!ValidateResolutionInputs())
                return;

            try
            {
                var resolution = GetResolutionFromInputs();
                
                // Test the resolution first, but don't block if it fails
                var testResult = TestResolution(currentMonitor.DeviceName, resolution);
                if (!testResult)
                {
                    var result = MessageBox.Show($"Resolution {resolution.Width}×{resolution.Height} @ {resolution.RefreshRate}Hz failed the compatibility test.\n\nThis doesn't necessarily mean it won't work, but it may not be optimal.\n\nDo you want to try applying it anyway?", 
                                               "Resolution Test Failed", MessageBoxButton.YesNo, MessageBoxImage.Question);
                    if (result == MessageBoxResult.No)
                        return;
                }
                
                var confirmResult = MessageBox.Show($"Are you sure you want to permanently apply resolution {resolution.Width}×{resolution.Height} @ {resolution.RefreshRate}Hz?\n\nThis change will be permanent until you change it again.", 
                                           "Confirm Resolution Change", MessageBoxButton.YesNo, MessageBoxImage.Question);
                
                if (confirmResult == MessageBoxResult.Yes)
                {
                    UpdateStatus("Applying resolution...");
                    
                    if (ApplyResolution(currentMonitor.DeviceName, resolution))
                    {
                        UpdateStatus($"Successfully applied resolution: {resolution.Width}×{resolution.Height} @ {resolution.RefreshRate}Hz");
                        LoadMonitorInformation(); // Refresh display
                        
                        MessageBox.Show($"Resolution {resolution.Width}×{resolution.Height} @ {resolution.RefreshRate}Hz has been applied successfully!", 
                                      "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show("Failed to apply the resolution. The resolution may not be supported or there may be a system error.", 
                                      "Application Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"Error applying resolution: {ex.Message}");
                MessageBox.Show($"Failed to apply resolution: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private bool ValidateResolutionInputs()
        {
            try
            {
                if (!int.TryParse(WidthTextBox.Text, out int width) || width <= 0)
                {
                    MessageBox.Show("Please enter a valid width (positive integer).", "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }

                if (!int.TryParse(HeightTextBox.Text, out int height) || height <= 0)
                {
                    MessageBox.Show("Please enter a valid height (positive integer).", "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }

                if (!int.TryParse(RefreshRateTextBox.Text, out int refreshRate) || refreshRate <= 0)
                {
                    MessageBox.Show("Please enter a valid refresh rate (positive integer).", "Invalid Input", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return false;
                }

                // Basic validation for reasonable limits
                if (width > 7680 || height > 4320)
                {
                    var result = MessageBox.Show("Resolution values seem very high. Please verify the input.\n\nDo you want to continue anyway?", 
                                               "High Resolution Warning", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                    if (result == MessageBoxResult.No)
                        return false;
                }

                if (refreshRate > 240)
                {
                    var result = MessageBox.Show("Refresh rate seems very high. Please verify the input.\n\nDo you want to continue anyway?", 
                                               "High Refresh Rate Warning", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                    if (result == MessageBoxResult.No)
                        return false;
                }

                // Check if this resolution is in the supported resolutions list
                if (currentMonitor != null)
                {
                    var isSupported = IsResolutionSupported(width, height, refreshRate);
                    if (!isSupported)
                    {
                        var result = MessageBox.Show($"Resolution {width}×{height} @ {refreshRate}Hz is not in the supported resolutions list.\n\nThis doesn't necessarily mean it won't work, but it may not be optimal.\n\nDo you want to continue anyway?", 
                                                   "Resolution Not in Supported List", MessageBoxButton.YesNo, MessageBoxImage.Question);
                        if (result == MessageBoxResult.No)
                            return false;
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                UpdateStatus($"Validation error: {ex.Message}");
                MessageBox.Show($"Error validating inputs: {ex.Message}", "Validation Error", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        private ResolutionInfo GetResolutionFromInputs()
        {
            try
            {
                var width = int.Parse(WidthTextBox.Text);
                var height = int.Parse(HeightTextBox.Text);
                var refreshRate = int.Parse(RefreshRateTextBox.Text);
                var colorDepth = ColorDepthComboBox.SelectedIndex == 0 ? 32 : ColorDepthComboBox.SelectedIndex == 1 ? 24 : 16;

                return new ResolutionInfo
                {
                    Width = width,
                    Height = height,
                    RefreshRate = refreshRate,
                    ColorDepth = colorDepth
                };
            }
            catch (Exception ex)
            {
                UpdateStatus($"Error parsing resolution inputs: {ex.Message}");
                throw new ArgumentException("Failed to parse resolution inputs. Please ensure all values are valid integers.", ex);
            }
        }

        private void UpdateStatus(string message)
        {
            try
            {
                if (StatusText != null)
                {
                    StatusText.Text = message;
                }
                
                // Update the status summary in the third column (if it exists)
                if (StatusSummary != null)
                {
                    StatusSummary.Text = message;
                }
                
                // Only output to console in debug builds
                #if DEBUG
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {message}");
                #endif
            }
            catch (Exception ex)
            {
                #if DEBUG
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Error updating status: {ex.Message}");
                #endif
            }
        }

        private void RestoreOriginalResolution()
        {
            if (originalResolution != null && currentMonitor != null)
            {
                try
                {
                    UpdateStatus("Restoring original resolution...");
                    
                    if (ApplyResolution(currentMonitor.DeviceName, originalResolution))
                    {
                        UpdateStatus("Successfully restored original resolution");
                    }
                    else
                    {
                        UpdateStatus("Failed to restore original resolution - manual intervention may be required");
                        MessageBox.Show($"Failed to restore original resolution: {originalResolution.Width}×{originalResolution.Height} @ {originalResolution.RefreshRate}Hz\n\nYou may need to manually restore your display settings through Windows Display Settings.", 
                                      "Restore Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
                    }
                }
                catch (Exception ex)
                {
                    UpdateStatus($"Error restoring original resolution: {ex.Message}");
                    MessageBox.Show($"Failed to restore original resolution: {ex.Message}\n\nYou may need to manually restore your display settings through Windows Display Settings.", 
                                  "Restore Failed", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            else
            {
                UpdateStatus("No original resolution to restore");
            }
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            try
            {
                if (isTestMode)
                {
                    UpdateStatus("Application closing - restoring original resolution...");
                    RestoreOriginalResolution();
                }
                
                // Stop the test timer if it's running
                if (testTimer != null && testTimer.IsEnabled)
                {
                    testTimer.Stop();
                }
                
                // Unsubscribe from system events
                SystemEvents.DisplaySettingsChanged -= SystemEvents_DisplaySettingsChanged;
            }
            catch (Exception ex)
            {
                // Log the error but don't prevent closing
                #if DEBUG
                Console.WriteLine($"Error during application closing: {ex.Message}");
                #endif
            }
            finally
            {
                base.OnClosing(e);
            }
        }

        #region Windows API Methods

        [DllImport("user32.dll")]
        private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumProc lpfnEnum, IntPtr dwData);

        [DllImport("user32.dll")]
        private static extern bool EnumDisplaySettings(string lpszDeviceName, uint iModeNum, ref DEVMODE lpDevMode);

        [DllImport("user32.dll")]
        private static extern bool ChangeDisplaySettings(ref DEVMODE lpDevMode, uint dwFlags);

        [DllImport("user32.dll")]
        private static extern bool ChangeDisplaySettingsEx(string lpszDeviceName, ref DEVMODE lpDevMode, IntPtr hwnd, uint dwflags, IntPtr lParam);

        [DllImport("kernel32.dll")]
        private static extern bool AllocConsole();
        
        [DllImport("kernel32.dll")]
        private static extern bool FreeConsole();

        private delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData);

        private bool MonitorEnumProcCallback(IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData)
        {
            // For simplicity, we'll use a basic approach to get monitor information
            // In a production app, you'd want to use more sophisticated monitor enumeration
            var monitorInfo = new MonitorInfo
            {
                DeviceName = $"Monitor {monitors.Count + 1}",
                Handle = hMonitor,
                Bounds = lprcMonitor
            };
            
            monitors.Add(monitorInfo);
            return true;
        }

        private ResolutionInfo GetCurrentResolution(string deviceName)
        {
            try
            {
                var devMode = new DEVMODE();
                devMode.dmSize = (ushort)Marshal.SizeOf(devMode);
                
                // Use ENUM_CURRENT_SETTINGS (-1) to get the current display mode, not the first available mode
                if (EnumDisplaySettings(deviceName, ENUM_CURRENT_SETTINGS, ref devMode))
                {
                    return new ResolutionInfo
                    {
                        Width = (int)devMode.dmPelsWidth,
                        Height = (int)devMode.dmPelsHeight,
                        RefreshRate = (int)devMode.dmDisplayFrequency,
                        ColorDepth = (int)devMode.dmBitsPerPel
                    };
                }
                
                return null;
            }
            catch (Exception ex)
            {
                UpdateStatus($"Error getting current resolution: {ex.Message}");
                return null;
            }
        }

        private List<ResolutionInfo> GetSupportedResolutions(string deviceName)
        {
            try
            {
                var resolutions = new List<ResolutionInfo>();
                var devMode = new DEVMODE();
                devMode.dmSize = (ushort)Marshal.SizeOf(devMode);
                
                uint modeNum = 0;
                while (EnumDisplaySettings(deviceName, modeNum, ref devMode))
                {
                    if (devMode.dmPelsWidth > 0 && devMode.dmPelsHeight > 0)
                    {
                        resolutions.Add(new ResolutionInfo
                        {
                            Width = (int)devMode.dmPelsWidth,
                            Height = (int)devMode.dmPelsHeight,
                            RefreshRate = (int)devMode.dmDisplayFrequency,
                            ColorDepth = (int)devMode.dmBitsPerPel
                        });
                    }
                    modeNum++;
                    
                    // Safety check to prevent infinite loops
                    if (modeNum > 1000)
                    {
                        UpdateStatus("Warning: Resolution enumeration limit reached");
                        break;
                    }
                }
                
                // Improved deduplication: group by width/height and select the best option for each
                var uniqueResolutions = resolutions
                    .GroupBy(r => new { r.Width, r.Height })
                    .Select(g => g.OrderByDescending(r => r.RefreshRate)
                                   .ThenByDescending(r => r.ColorDepth)
                                   .First())
                    .OrderByDescending(r => r.Width * r.Height)
                    .ToList();
                
                UpdateStatus($"Found {resolutions.Count} total modes, {uniqueResolutions.Count} unique resolutions");
                return uniqueResolutions;
            }
            catch (Exception ex)
            {
                UpdateStatus($"Error enumerating resolutions: {ex.Message}");
                return new List<ResolutionInfo>();
            }
        }

        private string GetMonitorDetails(string deviceName)
        {
            try
            {
                var currentRes = GetCurrentResolution(deviceName);
                if (currentRes != null)
                {
                    return $"Device: {deviceName}\n" +
                           $"Current: {currentRes.Width}×{currentRes.Height}\n" +
                           $"Refresh Rate: {currentRes.RefreshRate}Hz\n" +
                           $"Color Depth: {currentRes.ColorDepth}-bit\n" +
                           $"Aspect Ratio: {GetAspectRatio(currentRes.Width, currentRes.Height)}";
                }
                else
                {
                    return $"Device: {deviceName}\n" +
                           $"Current: Resolution not available\n" +
                           $"Refresh Rate: Not available\n" +
                           $"Color Depth: Not available\n" +
                           $"Aspect Ratio: Not available";
                }
            }
            catch (Exception ex)
            {
                return $"Error getting details: {ex.Message}";
            }
        }

        private string GetAspectRatio(int width, int height)
        {
            var gcd = GetGreatestCommonDivisor(width, height);
            return $"{width / gcd}:{height / gcd}";
        }

        private bool CanFillScreen(int resWidth, int resHeight, int nativeWidth, int nativeHeight)
        {
            try
            {
                if (nativeWidth <= 0 || nativeHeight <= 0)
                    return false;

                // Calculate aspect ratios
                var nativeAspectRatio = (double)nativeWidth / nativeHeight;
                var resAspectRatio = (double)resWidth / resHeight;

                // Allow for small differences (within 5% tolerance)
                var tolerance = 0.05;
                var aspectRatioDifference = Math.Abs(nativeAspectRatio - resAspectRatio);

                // Check if the resolution can fill the screen
                if (aspectRatioDifference <= tolerance)
                {
                    // Additional check: ensure the resolution isn't significantly smaller
                    var widthRatio = (double)resWidth / nativeWidth;
                    var heightRatio = (double)resHeight / nativeHeight;
                    
                    // Resolution should be at least 80% of native size to be considered "full screen"
                    return widthRatio >= 0.8 && heightRatio >= 0.8;
                }

                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error checking screen fill: {ex.Message}");
                return false;
            }
        }

        private ResolutionInfo FindBestResolution(List<ResolutionInfo> resolutions, ResolutionInfo nativeResolution)
        {
            try
            {
                if (resolutions == null || resolutions.Count == 0 || nativeResolution == null)
                    return null;

                // Filter resolutions that can fill the screen
                var fullScreenResolutions = resolutions.Where(r => 
                    CanFillScreen(r.Width, r.Height, nativeResolution.Width, nativeResolution.Height)).ToList();

                if (fullScreenResolutions.Count == 0)
                    return null;

                // Find the resolution closest to native resolution
                var bestResolution = fullScreenResolutions.OrderBy(r => 
                    Math.Abs(r.Width - nativeResolution.Width) + Math.Abs(r.Height - nativeResolution.Height)).First();

                return bestResolution;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error finding best resolution: {ex.Message}");
                return null;
            }
        }

        private bool IsResolutionSupported(int width, int height, int refreshRate)
        {
            try
            {
                if (SupportedResolutionsList.Items.Count == 0)
                    return false;

                foreach (var item in SupportedResolutionsList.Items)
                {
                    if (item is ResolutionListItem listItem)
                    {
                        var res = listItem.Resolution;
                        // Check if width and height match exactly, refresh rate can be flexible
                        if (res.Width == width && res.Height == height)
                        {
                            return true;
                        }
                    }
                }
                return false;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error checking if resolution is supported: {ex.Message}");
                return false;
            }
        }

        private void SupportedResolutionsList_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            try
            {
                UpdateStatus("Double-click detected on resolution list");
                
                if (SupportedResolutionsList.SelectedItem is ResolutionListItem listItem)
                {
                    var selectedResolution = listItem.Resolution;
                    UpdateStatus($"Double-clicked resolution: {selectedResolution.Width}×{selectedResolution.Height} @ {selectedResolution.RefreshRate}Hz");
                    
                    // Apply the selected resolution to the input fields
                    SetCustomFieldsFromResolution(selectedResolution);
                    
                    // Automatically apply the resolution after a short delay
                    var result = MessageBox.Show($"Double-click detected! Do you want to apply resolution {selectedResolution.Width}×{selectedResolution.Height} @ {selectedResolution.RefreshRate}Hz now?\n\nClick 'Yes' to apply immediately, 'No' to just set the custom fields.", 
                                               "Apply Resolution", MessageBoxButton.YesNo, MessageBoxImage.Question);
                    
                    if (result == MessageBoxResult.Yes)
                    {
                        UpdateStatus("Applying resolution from double-click...");
                        
                        if (ApplyResolution(currentMonitor.DeviceName, selectedResolution))
                        {
                            UpdateStatus($"Successfully applied resolution: {selectedResolution.Width}×{selectedResolution.Height} @ {selectedResolution.RefreshRate}Hz");
                            LoadMonitorInformation(); // Refresh display
                            
                            MessageBox.Show($"Resolution {selectedResolution.Width}×{selectedResolution.Height} @ {selectedResolution.RefreshRate}Hz has been applied successfully!", 
                                          "Success", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        else
                        {
                            MessageBox.Show("Failed to apply the resolution. The resolution may not be supported or there may be a system error.", 
                                          "Application Failed", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                    else
                    {
                        UpdateStatus("Resolution set in custom fields but not applied");
                    }
                }
                else
                {
                    UpdateStatus($"Selected item type: {SupportedResolutionsList.SelectedItem?.GetType().Name ?? "null"}");
                    if (SupportedResolutionsList.SelectedItem != null)
                    {
                        UpdateStatus($"Selected item content: {SupportedResolutionsList.SelectedItem}");
                    }
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"Error applying selected resolution: {ex.Message}");
                Console.WriteLine($"Double-click error: {ex.Message}");
            }
        }

        private void TestApplyFirstResolution_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (SupportedResolutionsList.Items.Count > 0 && 
                    SupportedResolutionsList.Items[0] is ResolutionListItem listItem)
                {
                    var selectedResolution = listItem.Resolution;
                    
                    // Apply the selected resolution to the input fields
                    WidthTextBox.Text = selectedResolution.Width.ToString();
                    HeightTextBox.Text = selectedResolution.Height.ToString();
                    RefreshRateTextBox.Text = selectedResolution.RefreshRate.ToString();
                    
                    // Update color depth if it matches
                    if (selectedResolution.ColorDepth == 32)
                        ColorDepthComboBox.SelectedIndex = 0;
                    else if (selectedResolution.ColorDepth == 24)
                        ColorDepthComboBox.SelectedIndex = 1;
                    else if (selectedResolution.ColorDepth == 16)
                        ColorDepthComboBox.SelectedIndex = 2;
                    
                    UpdateStatus($"Test: Applied first resolution: {selectedResolution.Width}×{selectedResolution.Height} @ {selectedResolution.RefreshRate}Hz");
                }
                else
                {
                    UpdateStatus("Test: No resolutions available to apply");
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"Test error: {ex.Message}");
            }
        }

        private void SupportedResolutionsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            try
            {
                if (SupportedResolutionsList.SelectedItem is ResolutionListItem listItem)
                {
                    var selectedResolution = listItem.Resolution;
                    UpdateStatus($"Selection changed to: {selectedResolution.Width}×{selectedResolution.Height} @ {selectedResolution.RefreshRate}Hz");
                    
                    // Apply the selected resolution to the input fields on single click
                    SetCustomFieldsFromResolution(selectedResolution);
                }
                else
                {
                    UpdateStatus($"Selection changed to: {SupportedResolutionsList.SelectedItem?.GetType().Name ?? "null"}");
                }
            }
            catch (Exception ex)
            {
                UpdateStatus($"Selection change error: {ex.Message}");
            }
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                // Ensure window fits within screen bounds
                EnsureWindowFitsScreen();
                
                // Center the window on the screen
                CenterWindowOnScreen();
                
                UpdateStatus("Window loaded and positioned");
            }
            catch (Exception ex)
            {
                UpdateStatus($"Window load error: {ex.Message}");
            }
        }

        private void SystemEvents_DisplaySettingsChanged(object sender, EventArgs e)
        {
            try
            {
                // Ensure window fits within new screen bounds
                Dispatcher.Invoke(() =>
                {
                    EnsureWindowFitsScreen();
                    CenterWindowOnScreen();
                    UpdateStatus("Display settings changed - window repositioned");
                });
            }
            catch (Exception ex)
            {
                UpdateStatus($"Display settings change error: {ex.Message}");
            }
        }

        private void EnsureWindowFitsScreen()
        {
            try
            {
                var screenWidth = SystemParameters.PrimaryScreenWidth;
                var screenHeight = SystemParameters.PrimaryScreenHeight;
                
                // Use more aggressive sizing for smaller screens
                var maxWidth = screenWidth * 0.85;
                var maxHeight = screenHeight * 0.85;
                
                // For very small screens, use even more space
                if (screenWidth <= 1024 || screenHeight <= 768)
                {
                    maxWidth = screenWidth * 0.95;
                    maxHeight = screenHeight * 0.95;
                }
                
                // Adjust minimum sizes for small screens
                var effectiveMinWidth = Math.Min(this.MinWidth, maxWidth);
                var effectiveMinHeight = Math.Min(this.MinHeight, maxHeight);
                
                // Set the window size
                if (this.Width > maxWidth || this.ActualWidth > maxWidth)
                {
                    this.Width = maxWidth;
                }
                
                if (this.Height > maxHeight || this.ActualHeight > maxHeight)
                {
                    this.Height = maxHeight;
                }
                
                // Ensure minimum sizes (but not larger than screen allows)
                if (this.Width < effectiveMinWidth)
                {
                    this.Width = effectiveMinWidth;
                }
                
                if (this.Height < effectiveMinHeight)
                {
                    this.Height = effectiveMinHeight;
                }
                
                UpdateStatus($"Window sized for screen: {screenWidth}x{screenHeight} -> {this.Width}x{this.Height}");
            }
            catch (Exception ex)
            {
                #if DEBUG
                Console.WriteLine($"Error ensuring window fits screen: {ex.Message}");
                #endif
            }
        }

        private void CenterWindowOnScreen()
        {
            try
            {
                var screenWidth = SystemParameters.PrimaryScreenWidth;
                var screenHeight = SystemParameters.PrimaryScreenHeight;
                
                var windowWidth = this.ActualWidth;
                var windowHeight = this.ActualHeight;
                
                // Calculate center position
                var left = (screenWidth - windowWidth) / 2;
                var top = (screenHeight - windowHeight) / 2;
                
                // Ensure window is fully visible
                if (left < 0) left = 0;
                if (top < 0) top = 0;
                if (left + windowWidth > screenWidth) left = screenWidth - windowWidth;
                if (top + windowHeight > screenHeight) top = screenHeight - windowHeight;
                
                this.Left = left;
                this.Top = top;
            }
            catch (Exception ex)
            {
                #if DEBUG
                Console.WriteLine($"Error centering window: {ex.Message}");
                #endif
            }
        }

        private bool TestResolution(string deviceName, ResolutionInfo resolution)
        {
            try
            {
                var devMode = new DEVMODE();
                devMode.dmSize = (ushort)Marshal.SizeOf(devMode);
                devMode.dmPelsWidth = (uint)resolution.Width;
                devMode.dmPelsHeight = (uint)resolution.Height;
                devMode.dmDisplayFrequency = (uint)resolution.RefreshRate;
                devMode.dmBitsPerPel = (uint)resolution.ColorDepth;
                devMode.dmFields = DM_PELSWIDTH | DM_PELSHEIGHT | DM_DISPLAYFREQUENCY | DM_BITSPERPEL;

                // First try with the exact settings
                var result = ChangeDisplaySettingsEx(deviceName, ref devMode, IntPtr.Zero, CDS_TEST, IntPtr.Zero);
                if (result)
                {
                    UpdateStatus($"Resolution test passed: {resolution.Width}×{resolution.Height} @ {resolution.RefreshRate}Hz");
                    return true;
                }

                var error = Marshal.GetLastWin32Error();
                UpdateStatus($"Exact resolution test failed with error code: {error}");

                // If exact test fails, try with more flexible settings
                // Try without refresh rate constraint
                devMode.dmFields = DM_PELSWIDTH | DM_PELSHEIGHT | DM_BITSPERPEL;
                result = ChangeDisplaySettingsEx(deviceName, ref devMode, IntPtr.Zero, CDS_TEST, IntPtr.Zero);
                if (result)
                {
                    UpdateStatus($"Resolution test passed (without refresh rate constraint): {resolution.Width}×{resolution.Height}");
                    return true;
                }

                error = Marshal.GetLastWin32Error();
                UpdateStatus($"Flexible resolution test failed with error code: {error}");

                // Try with default color depth (32-bit)
                devMode.dmFields = DM_PELSWIDTH | DM_PELSHEIGHT;
                devMode.dmBitsPerPel = 32;
                result = ChangeDisplaySettingsEx(deviceName, ref devMode, IntPtr.Zero, CDS_TEST, IntPtr.Zero);
                if (result)
                {
                    UpdateStatus($"Resolution test passed (with default color depth): {resolution.Width}×{resolution.Height}");
                    return true;
                }

                error = Marshal.GetLastWin32Error();
                UpdateStatus($"Final resolution test failed with error code: {error}");
                return false;
            }
            catch (Exception ex)
            {
                UpdateStatus($"Resolution test error: {ex.Message}");
                return false;
            }
        }

        private bool ApplyResolution(string deviceName, ResolutionInfo resolution)
        {
            try
            {
                var devMode = new DEVMODE();
                devMode.dmSize = (ushort)Marshal.SizeOf(devMode);
                devMode.dmPelsWidth = (uint)resolution.Width;
                devMode.dmPelsHeight = (uint)resolution.Height;
                devMode.dmDisplayFrequency = (uint)resolution.RefreshRate;
                devMode.dmBitsPerPel = (uint)resolution.ColorDepth;
                devMode.dmFields = DM_PELSWIDTH | DM_PELSHEIGHT | DM_DISPLAYFREQUENCY | DM_BITSPERPEL;

                // First try with exact settings
                var result = ChangeDisplaySettingsEx(deviceName, ref devMode, IntPtr.Zero, CDS_UPDATEREGISTRY, IntPtr.Zero);
                if (result)
                {
                    UpdateStatus($"Resolution applied successfully: {resolution.Width}×{resolution.Height} @ {resolution.RefreshRate}Hz");
                    return true;
                }

                var error = Marshal.GetLastWin32Error();
                UpdateStatus($"Exact resolution application failed with error code: {error}");

                // Try without refresh rate constraint
                devMode.dmFields = DM_PELSWIDTH | DM_PELSHEIGHT | DM_BITSPERPEL;
                result = ChangeDisplaySettingsEx(deviceName, ref devMode, IntPtr.Zero, CDS_UPDATEREGISTRY, IntPtr.Zero);
                if (result)
                {
                    UpdateStatus($"Resolution applied (without refresh rate constraint): {resolution.Width}×{resolution.Height}");
                    return true;
                }

                error = Marshal.GetLastWin32Error();
                UpdateStatus($"Flexible resolution application failed with error code: {error}");

                // Try with default color depth (32-bit)
                devMode.dmFields = DM_PELSWIDTH | DM_PELSHEIGHT;
                devMode.dmBitsPerPel = 32;
                result = ChangeDisplaySettingsEx(deviceName, ref devMode, IntPtr.Zero, CDS_UPDATEREGISTRY, IntPtr.Zero);
                if (result)
                {
                    UpdateStatus($"Resolution applied (with default color depth): {resolution.Width}×{resolution.Height}");
                    return true;
                }

                error = Marshal.GetLastWin32Error();
                UpdateStatus($"Final resolution application failed with error code: {error}");
                return false;
            }
            catch (Exception ex)
            {
                UpdateStatus($"Resolution application error: {ex.Message}");
                return false;
            }
        }

        #endregion

        #region Quick Preset Handlers

        private void HDButton_Click(object sender, RoutedEventArgs e)
        {
            SetCustomFieldsFromResolution(new ResolutionInfo { Width = 1280, Height = 720, RefreshRate = 60, ColorDepth = 32 });
        }

        private void FullHDButton_Click(object sender, RoutedEventArgs e)
        {
            SetCustomFieldsFromResolution(new ResolutionInfo { Width = 1920, Height = 1080, RefreshRate = 60, ColorDepth = 32 });
        }

        private void TwoKButton_Click(object sender, RoutedEventArgs e)
        {
            SetCustomFieldsFromResolution(new ResolutionInfo { Width = 2560, Height = 1440, RefreshRate = 60, ColorDepth = 32 });
        }

        private void FourKButton_Click(object sender, RoutedEventArgs e)
        {
            SetCustomFieldsFromResolution(new ResolutionInfo { Width = 3840, Height = 2160, RefreshRate = 60, ColorDepth = 32 });
        }

        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            if (originalResolution != null)
            {
                var result = MessageBox.Show($"Reset to original resolution {originalResolution.Width}×{originalResolution.Height} @ {originalResolution.RefreshRate}Hz?",
                                           "Reset Resolution", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (result == MessageBoxResult.Yes)
                {
                    if (ApplyResolution(currentMonitor?.DeviceName, originalResolution))
                    {
                        UpdateStatus("Resolution reset to original settings");
                        LoadMonitorInformation(); // Refresh display
                    }
                    else
                    {
                        UpdateStatus("Failed to reset resolution");
                    }
                }
            }
            else
            {
                UpdateStatus("No original resolution saved");
            }
        }

        #endregion

        #region Constants

        private const uint DM_PELSWIDTH = 0x00080000;
        private const uint DM_PELSHEIGHT = 0x00100000;
        private const uint DM_DISPLAYFREQUENCY = 0x00400000;
        private const uint DM_BITSPERPEL = 0x00040000;
        private const uint CDS_TEST = 0x00000002;
        private const uint CDS_UPDATEREGISTRY = 0x00000001;
        private const uint ENUM_CURRENT_SETTINGS = unchecked((uint)-1);

        #endregion
    }

    #region Data Models

    public class MonitorInfo
    {
        public string DeviceName { get; set; }
        public IntPtr Handle { get; set; }
        public RECT Bounds { get; set; }
    }

    public class ResolutionInfo
    {
        public int Width { get; set; }
        public int Height { get; set; }
        public int RefreshRate { get; set; }
        public int ColorDepth { get; set; }
    }

    public class ResolutionListItem
    {
        public string DisplayText { get; set; }
        public ResolutionInfo Resolution { get; set; }

        public override string ToString()
        {
            return DisplayText;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int left;
        public int top;
        public int right;
        public int bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmDeviceName;
        public ushort dmSpecVersion;
        public ushort dmDriverVersion;
        public ushort dmSize;
        public ushort dmDriverExtra;
        public uint dmFields;
        public int dmPositionX;
        public int dmPositionY;
        public uint dmDisplayOrientation;
        public uint dmDisplayFixedOutput;
        public short dmColor;
        public short dmDuplex;
        public short dmYResolution;
        public short dmTTOption;
        public short dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string dmFormName;
        public ushort dmLogPixels;
        public uint dmBitsPerPel;
        public uint dmPelsWidth;
        public uint dmPelsHeight;
        public uint dmDisplayFlags;
        public uint dmDisplayFrequency;
    }

    #endregion
}
