using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace MsStoreAccountSwitcher
{
    [DataContract]
    public class StoreProfile
    {
        [DataMember] public string ProfileId { get; set; }
        [DataMember] public string Label { get; set; }
        [DataMember] public string WebAccountId { get; set; }
        [DataMember] public string StoreDisplayName { get; set; }
        [DataMember] public string StoreRegionCache { get; set; }
        [DataMember] public int BindGeoId { get; set; }
        [DataMember] public string BindGeoCode { get; set; }
        [DataMember] public string SavedAt { get; set; }
        [DataMember] public string LastSwitchedAt { get; set; }
    }

    [DataContract]
    public class AppConfig
    {
        [DataMember] public bool OpenStoreAfterSwitch { get; set; }
        [DataMember] public bool RestartXboxAfterSwitch { get; set; }
        [DataMember] public bool MinimizeToTray { get; set; }
        [DataMember] public string Language { get; set; }
        [DataMember] public List<StoreProfile> Profiles { get; set; }

        public AppConfig()
        {
            Profiles = new List<StoreProfile>();
            OpenStoreAfterSwitch = false;
            RestartXboxAfterSwitch = true;
            MinimizeToTray = false;
            Language = "";
        }
    }

    public class LiveStoreState
    {
        public string PrimaryWebAccountId { get; set; }
        public string SettingsWebAccountId { get; set; }
        public string EffectiveWebAccountId
        {
            get
            {
                if (!string.IsNullOrEmpty(PrimaryWebAccountId)) return PrimaryWebAccountId;
                return SettingsWebAccountId ?? string.Empty;
            }
        }
        public string DisplayName { get; set; }
        public string StoreRegionCache { get; set; }
        public bool IsAuthenticated { get; set; }
        public bool DefaultUserSignedOut { get; set; }
        public int CurrentWindowsGeoId { get; set; }
        public string CurrentWindowsGeoCode { get; set; }
        public bool StorePackageExists { get; set; }
        public string DiagnosticNote { get; set; }
    }

    public class GeoOption
    {
        public int GeoId { get; set; }
        public string Code { get; set; }
        public string DisplayNameZh { get; set; }
        public string DisplayNameEn { get; set; }

        public GeoOption(int geoId, string code, string displayNameZh, string displayNameEn)
        {
            GeoId = geoId;
            Code = code;
            DisplayNameZh = displayNameZh;
            DisplayNameEn = displayNameEn;
        }

        public string DisplayName
        {
            get { return Strings.IsEnglish ? DisplayNameEn : DisplayNameZh; }
        }

        public override string ToString()
        {
            if (GeoId == 0) return DisplayName;
            return string.Format("{0} ({1})", DisplayName, Code);
        }
    }

    public static class StoreEngine
    {
        private const string StoreRegSubKey = @"Software\Microsoft\Windows\CurrentVersion\Store";
        private const string PrimaryWebAccountIdValue = "PrimaryWebAccountId";
        private const string GeoRegSubKey = @"Control Panel\International\Geo";
        private const string StorePackageDirName = "Microsoft.WindowsStore_8wekyb3d8bbwe";

        public static readonly GeoOption[] CommonRegions = new GeoOption[]
        {
            new GeoOption(0, "", "不更改 Windows 地区（保持当前设置）", "Do not change Windows region (keep current)"),
            new GeoOption(45, "CN", "中国大陆", "China"),
            new GeoOption(104, "HK", "中国香港", "Hong Kong SAR"),
            new GeoOption(237, "TW", "中国台湾", "Taiwan"),
            new GeoOption(244, "US", "美国", "United States"),
            new GeoOption(122, "JP", "日本", "Japan"),
            new GeoOption(242, "GB", "英国", "United Kingdom"),
            new GeoOption(235, "TR", "土耳其", "Turkey"),
            new GeoOption(201, "PH", "菲律宾", "Philippines"),
            new GeoOption(11, "AR", "阿根廷", "Argentina"),
            new GeoOption(113, "IN", "印度", "India"),
            new GeoOption(67, "EG", "埃及", "Egypt"),
            new GeoOption(175, "NG", "尼日利亚", "Nigeria"),
            new GeoOption(215, "SG", "新加坡", "Singapore"),
            new GeoOption(12, "AU", "澳大利亚", "Australia"),
            new GeoOption(39, "CA", "加拿大", "Canada"),
            new GeoOption(94, "DE", "德国", "Germany"),
            new GeoOption(134, "KR", "韩国", "South Korea"),
            new GeoOption(32, "BR", "巴西", "Brazil")
        };

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        private static extern int RegLoadAppKeyW(
            string lpFile,
            out SafeRegistryHandle phkResult,
            uint samDesired,
            uint dwOptions,
            uint Reserved);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        private static extern int RegQueryValueExW(
            SafeRegistryHandle hKey,
            string lpValueName,
            IntPtr lpReserved,
            out uint lpType,
            byte[] lpData,
            ref uint lpcbData);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetUserGeoID(int geoId);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetUserGeoName(string geoName);

        public static string DataRootDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "MsStoreAccountSwitcher");
            }
        }

        public static string ProfilesRootDir
        {
            get { return Path.Combine(DataRootDir, "Profiles"); }
        }

        public static string BackupsRootDir
        {
            get { return Path.Combine(DataRootDir, "Backups"); }
        }

        public static string LastBackupDir
        {
            get { return Path.Combine(BackupsRootDir, "LastBeforeSwitch"); }
        }

        public static string ConfigFilePath
        {
            get { return Path.Combine(DataRootDir, "config.json"); }
        }

        public static string StorePackagePath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "Packages",
                    StorePackageDirName);
            }
        }

        public static string StoreSettingsDir
        {
            get { return Path.Combine(StorePackagePath, "Settings"); }
        }

        public static string StoreSettingsDatPath
        {
            get { return Path.Combine(StoreSettingsDir, "settings.dat"); }
        }

        public static string StoreTokenBrokerCacheDir
        {
            get { return Path.Combine(StorePackagePath, "AC", "TokenBroker", "Cache"); }
        }

        public static void EnsureDirectories()
        {
            Directory.CreateDirectory(DataRootDir);
            Directory.CreateDirectory(ProfilesRootDir);
            Directory.CreateDirectory(BackupsRootDir);
        }

        public static AppConfig LoadConfig()
        {
            EnsureDirectories();
            if (!File.Exists(ConfigFilePath))
            {
                return new AppConfig();
            }

            try
            {
                using (var fs = File.OpenRead(ConfigFilePath))
                {
                    var serializer = new DataContractJsonSerializer(typeof(AppConfig));
                    var cfg = serializer.ReadObject(fs) as AppConfig;
                    if (cfg == null) return new AppConfig();
                    if (cfg.Profiles == null) cfg.Profiles = new List<StoreProfile>();
                    return cfg;
                }
            }
            catch
            {
                return new AppConfig();
            }
        }

        public static void SaveConfig(AppConfig config)
        {
            EnsureDirectories();
            string tempPath = ConfigFilePath + ".tmp";
            using (var fs = File.Create(tempPath))
            {
                var serializer = new DataContractJsonSerializer(typeof(AppConfig));
                serializer.WriteObject(fs, config);
            }
            if (File.Exists(ConfigFilePath))
            {
                File.Delete(ConfigFilePath);
            }
            File.Move(tempPath, ConfigFilePath);
        }

        public static LiveStoreState ReadLiveState()
        {
            var state = new LiveStoreState();
            state.StorePackageExists = Directory.Exists(StorePackagePath) && File.Exists(StoreSettingsDatPath);

            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(StoreRegSubKey, false))
                {
                    if (key != null)
                    {
                        object val = key.GetValue(PrimaryWebAccountIdValue);
                        state.PrimaryWebAccountId = val != null ? val.ToString().Trim() : string.Empty;
                    }
                }
            }
            catch (Exception ex)
            {
                state.DiagnosticNote = "读取注册表失败: " + ex.Message;
            }

            try
            {
                using (var geoKey = Registry.CurrentUser.OpenSubKey(GeoRegSubKey, false))
                {
                    if (geoKey != null)
                    {
                        object nationObj = geoKey.GetValue("Nation");
                        int geoId;
                        if (nationObj != null && int.TryParse(nationObj.ToString(), out geoId))
                        {
                            state.CurrentWindowsGeoId = geoId;
                        }
                        object nameObj = geoKey.GetValue("Name");
                        state.CurrentWindowsGeoCode = nameObj != null ? nameObj.ToString().Trim() : string.Empty;
                    }
                }
            }
            catch
            {
            }

            if (state.StorePackageExists)
            {
                ReadStoreSettingsMetadata(StoreSettingsDatPath, state);
            }
            else
            {
                state.DiagnosticNote = "未找到 Microsoft Store 本地配置目录。";
            }

            return state;
        }

        private static void ReadStoreSettingsMetadata(string settingsDatPath, LiveStoreState target)
        {
            string tempFile = Path.Combine(Path.GetTempPath(), "msstore_ro_" + Guid.NewGuid().ToString("N") + ".dat");
            try
            {
                // Copy with ReadWrite sharing so we can inspect even if Store is open
                using (var src = new FileStream(settingsDatPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (var dst = new FileStream(tempFile, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    src.CopyTo(dst);
                }

                SafeRegistryHandle handle;
                int rc = RegLoadAppKeyW(tempFile, out handle, 0x20019 /* KEY_READ */, 0, 0);
                if (rc != 0)
                {
                    target.DiagnosticNote = "无法读取 settings.dat (错误码 " + rc + ")";
                    return;
                }

                using (handle)
                using (var root = RegistryKey.FromHandle(handle))
                {
                    // 1. Read CachedAccounts
                    string firstCachedId = null;
                    using (var cachedAcc = root.OpenSubKey(@"LocalState\Identity\CachedAccounts", false))
                    {
                        if (cachedAcc != null)
                        {
                            string[] names = cachedAcc.GetValueNames();
                            if (names != null && names.Length > 0)
                            {
                                firstCachedId = names[0];
                            }
                        }
                    }

                    // 2. Read PersistentSettings
                    using (var persist = root.OpenSubKey(@"LocalState\PersistentSettings", false))
                    {
                        if (persist != null)
                        {
                            string regUser = ReadUwpString(persist, "AlwaysPromptBeforePurchaseRegistryUser");
                            target.SettingsWebAccountId = !string.IsNullOrEmpty(firstCachedId) ? firstCachedId : regUser;
                            target.StoreRegionCache = ReadUwpString(persist, "MicrosoftGraphAccountRegionCache");
                            target.IsAuthenticated = ReadUwpBool(persist, "CachedIsAuthenticated", false);
                            target.DefaultUserSignedOut = ReadUwpBool(persist, "DefaultUserSignedOut", false);
                        }
                    }

                    // 3. Read display name from CachedIdentities\<id>.Msa
                    string lookupId = !string.IsNullOrEmpty(target.SettingsWebAccountId)
                        ? target.SettingsWebAccountId
                        : target.PrimaryWebAccountId;

                    if (!string.IsNullOrEmpty(lookupId))
                    {
                        using (var idKey = root.OpenSubKey(@"LocalState\Identity\CachedIdentities\" + lookupId + ".Msa", false))
                        {
                            if (idKey != null)
                            {
                                string first = ReadUwpString(idKey, "FirstName");
                                string last = ReadUwpString(idKey, "LastName");
                                string full = (first + " " + last).Trim();
                                if (!string.IsNullOrEmpty(full))
                                {
                                    target.DisplayName = full;
                                }
                            }
                        }
                    }

                    // Fallback: scan CachedIdentities subkeys if DisplayName still empty
                    if (string.IsNullOrEmpty(target.DisplayName))
                    {
                        using (var cachedIds = root.OpenSubKey(@"LocalState\Identity\CachedIdentities", false))
                        {
                            if (cachedIds != null)
                            {
                                foreach (string subName in cachedIds.GetSubKeyNames())
                                {
                                    if (subName.EndsWith(".Msa", StringComparison.OrdinalIgnoreCase))
                                    {
                                        using (var idKey = cachedIds.OpenSubKey(subName, false))
                                        {
                                            if (idKey != null)
                                            {
                                                string first = ReadUwpString(idKey, "FirstName");
                                                string last = ReadUwpString(idKey, "LastName");
                                                string full = (first + " " + last).Trim();
                                                if (!string.IsNullOrEmpty(full))
                                                {
                                                    target.DisplayName = full;
                                                    if (string.IsNullOrEmpty(target.SettingsWebAccountId))
                                                    {
                                                        target.SettingsWebAccountId = subName.Substring(0, subName.Length - 4);
                                                    }
                                                    break;
                                                }
                                            }
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                target.DiagnosticNote = "解析商店快照元数据时出现提示: " + ex.Message;
            }
            finally
            {
                try
                {
                    if (File.Exists(tempFile)) File.Delete(tempFile);
                    // Clean up any temp hive logs if OS created them
                    foreach (string extra in Directory.GetFiles(Path.GetTempPath(), Path.GetFileName(tempFile) + ".*"))
                    {
                        try { File.Delete(extra); } catch { }
                    }
                }
                catch { }
            }
        }

        private static string ReadUwpString(RegistryKey key, string valueName)
        {
            uint type;
            byte[] buf = ReadRawRegValue(key, valueName, out type);
            if (buf == null || buf.Length <= 8) return string.Empty;
            if (type == 0x5F5E10C) // UWP ApplicationData String (UTF-16LE + null + 8-byte FILETIME)
            {
                return Encoding.Unicode.GetString(buf, 0, buf.Length - 8).TrimEnd('\0');
            }
            return string.Empty;
        }

        private static bool ReadUwpBool(RegistryKey key, string valueName, bool defaultVal)
        {
            uint type;
            byte[] buf = ReadRawRegValue(key, valueName, out type);
            if (buf == null || buf.Length < 9) return defaultVal;
            if (type == 0x5F5E10B) // UWP ApplicationData Boolean (1 byte + 8-byte FILETIME)
            {
                return buf[0] != 0;
            }
            return defaultVal;
        }

        private static byte[] ReadRawRegValue(RegistryKey key, string valueName, out uint type)
        {
            type = 0;
            uint size = 0;
            int rc = RegQueryValueExW(key.Handle, valueName, IntPtr.Zero, out type, null, ref size);
            if (rc != 0 || size == 0) return null;
            byte[] buf = new byte[size];
            rc = RegQueryValueExW(key.Handle, valueName, IntPtr.Zero, out type, buf, ref size);
            if (rc != 0) return null;
            return buf;
        }

        public static bool IsStoreRunning()
        {
            return Process.GetProcessesByName("WinStore.App").Length > 0;
        }

        public static void CloseStoreGracefully(int timeoutMs)
        {
            var procs = Process.GetProcessesByName("WinStore.App");
            if (procs.Length == 0) return;

            foreach (var p in procs)
            {
                try
                {
                    p.CloseMainWindow();
                }
                catch { }
            }

            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                if (Process.GetProcessesByName("WinStore.App").Length == 0)
                {
                    break;
                }
                Thread.Sleep(120);
            }

            foreach (var p in Process.GetProcessesByName("WinStore.App"))
            {
                try
                {
                    p.Kill();
                    p.WaitForExit(1500);
                }
                catch { }
            }

            // Wait briefly for settings.dat exclusive handle to be released
            WaitForSettingsDatUnlocked(3000);
        }

        private static void WaitForSettingsDatUnlocked(int timeoutMs)
        {
            if (!File.Exists(StoreSettingsDatPath)) return;
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < timeoutMs)
            {
                try
                {
                    using (var fs = new FileStream(StoreSettingsDatPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    {
                        return;
                    }
                }
                catch
                {
                    Thread.Sleep(150);
                }
            }
        }

        public static string GetProfileDir(string profileId)
        {
            return Path.Combine(ProfilesRootDir, profileId);
        }

        public static StoreProfile CaptureCurrentProfile(AppConfig config, string customLabel, int bindGeoId, string bindGeoCode, StoreProfile existingToUpdate)
        {
            EnsureDirectories();

            // Close Store first so settings.dat flushes all dirty buffers to disk cleanly
            CloseStoreGracefully(2500);

            var live = ReadLiveState();
            if (!live.StorePackageExists)
            {
                throw new InvalidOperationException(Strings.T(
                    "未找到 Microsoft Store 数据文件，无法保存快照。",
                    "Microsoft Store local data files were not found. Cannot capture snapshot."));
            }

            if (string.IsNullOrEmpty(live.EffectiveWebAccountId))
            {
                throw new InvalidOperationException(Strings.T(
                    "当前微软商店似乎尚未登录任何账号，请先打开微软商店登录目标账号后再保存快照。",
                    "No signed-in Microsoft Store account detected. Please sign in inside Microsoft Store first."));
            }

            StoreProfile profile = existingToUpdate;
            if (profile == null)
            {
                profile = new StoreProfile();
                profile.ProfileId = "acct_" + live.EffectiveWebAccountId + "_" + DateTime.Now.ToString("yyyyMMddHHmmss");
                config.Profiles.Add(profile);
            }

            profile.Label = string.IsNullOrWhiteSpace(customLabel)
                ? (!string.IsNullOrEmpty(live.DisplayName) ? live.DisplayName : live.EffectiveWebAccountId)
                : customLabel.Trim();
            profile.WebAccountId = live.EffectiveWebAccountId;
            profile.StoreDisplayName = live.DisplayName ?? string.Empty;
            profile.StoreRegionCache = live.StoreRegionCache ?? string.Empty;
            profile.BindGeoId = bindGeoId;
            profile.BindGeoCode = bindGeoCode ?? string.Empty;
            profile.SavedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

            string dir = GetProfileDir(profile.ProfileId);
            SaveSnapshotToDirectory(dir, live.EffectiveWebAccountId);
            SaveConfig(config);

            return profile;
        }

        private static void SaveSnapshotToDirectory(string targetDir, string webAccountId)
        {
            Directory.CreateDirectory(targetDir);

            // 1. Save PrimaryWebAccountId text
            File.WriteAllText(Path.Combine(targetDir, "PrimaryWebAccountId.txt"), webAccountId ?? string.Empty, Encoding.UTF8);

            // 2. Copy settings.dat
            string destSettings = Path.Combine(targetDir, "settings.dat");
            File.Copy(StoreSettingsDatPath, destSettings, true);

            // 3. Copy AC\TokenBroker\Cache\*.tbres
            string tbDest = Path.Combine(targetDir, "TokenBrokerCache");
            if (Directory.Exists(tbDest))
            {
                Directory.Delete(tbDest, true);
            }
            Directory.CreateDirectory(tbDest);

            if (Directory.Exists(StoreTokenBrokerCacheDir))
            {
                foreach (string file in Directory.GetFiles(StoreTokenBrokerCacheDir, "*.tbres"))
                {
                    try
                    {
                        File.Copy(file, Path.Combine(tbDest, Path.GetFileName(file)), true);
                    }
                    catch { }
                }
            }
        }

        public static void CreateSafetyBackup(string backupDir)
        {
            CloseStoreGracefully(2500);
            var live = ReadLiveState();
            if (!live.StorePackageExists) return;

            SaveSnapshotToDirectory(backupDir, live.EffectiveWebAccountId);
            File.WriteAllText(
                Path.Combine(backupDir, "GeoBackup.txt"),
                string.Format("{0}|{1}", live.CurrentWindowsGeoId, live.CurrentWindowsGeoCode ?? string.Empty),
                Encoding.UTF8);
        }

        public static void SwitchToProfile(AppConfig config, StoreProfile profile, bool openStoreAfter, bool restartXboxAfter)
        {
            if (profile == null) throw new ArgumentNullException("profile");

            string dir = GetProfileDir(profile.ProfileId);
            string snapSettings = Path.Combine(dir, "settings.dat");
            if (!File.Exists(snapSettings))
            {
                throw new FileNotFoundException(Strings.T(
                    "找不到该账号的快照文件，请重新登录并更新快照。",
                    "Snapshot file not found for this account. Please sign in again and update the snapshot."), snapSettings);
            }

            // Ensure initial permanent backup exists once
            string firstBackupDir = Path.Combine(BackupsRootDir, "InitialBackup");
            if (!Directory.Exists(firstBackupDir))
            {
                CreateSafetyBackup(firstBackupDir);
            }

            // Always update rolling pre-switch rollback point
            CreateSafetyBackup(LastBackupDir);

            // Restore snapshot into live Store
            ApplySnapshotFromDirectory(dir, profile.WebAccountId);

            // Optional Windows region switch
            if (profile.BindGeoId > 0)
            {
                ApplyWindowsRegion(profile.BindGeoId, profile.BindGeoCode);
            }

            profile.LastSwitchedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            SaveConfig(config);

            if (openStoreAfter)
            {
                OpenMicrosoftStore();
            }

            if (restartXboxAfter)
            {
                RestartOrLaunchXboxApp();
            }
        }

        public static bool HasLastBackup()
        {
            return File.Exists(Path.Combine(LastBackupDir, "settings.dat"));
        }

        public static void RestoreLastBackup()
        {
            if (!HasLastBackup())
            {
                throw new InvalidOperationException(Strings.T(
                    "尚无上一次切换前的回退点。",
                    "No rollback backup is available yet."));
            }

            string idFile = Path.Combine(LastBackupDir, "PrimaryWebAccountId.txt");
            string webAccountId = File.Exists(idFile) ? File.ReadAllText(idFile, Encoding.UTF8).Trim() : string.Empty;

            CloseStoreGracefully(2500);
            ApplySnapshotFromDirectory(LastBackupDir, webAccountId);

            string geoFile = Path.Combine(LastBackupDir, "GeoBackup.txt");
            if (File.Exists(geoFile))
            {
                string[] parts = File.ReadAllText(geoFile, Encoding.UTF8).Trim().Split('|');
                int geoId;
                if (parts.Length >= 1 && int.TryParse(parts[0], out geoId) && geoId > 0)
                {
                    string code = parts.Length >= 2 ? parts[1] : string.Empty;
                    ApplyWindowsRegion(geoId, code);
                }
            }
        }

        private static void ApplySnapshotFromDirectory(string snapshotDir, string webAccountId)
        {
            CloseStoreGracefully(3000);

            string snapSettings = Path.Combine(snapshotDir, "settings.dat");
            if (!File.Exists(snapSettings))
            {
                throw new FileNotFoundException("快照缺少 settings.dat", snapSettings);
            }

            // 1. Clean up stale hive transaction log files so Windows doesn't replay old account transactions
            if (Directory.Exists(StoreSettingsDir))
            {
                string[] stalePatterns = new string[] { "settings.dat.LOG*", "settings.dat.blf", "settings.dat*.regtrans-ms" };
                foreach (string pattern in stalePatterns)
                {
                    foreach (string f in Directory.GetFiles(StoreSettingsDir, pattern))
                    {
                        try { File.Delete(f); } catch { }
                    }
                }
            }

            // 2. Atomically replace settings.dat
            string tmpTarget = StoreSettingsDatPath + ".switching";
            File.Copy(snapSettings, tmpTarget, true);
            try
            {
                if (File.Exists(StoreSettingsDatPath))
                {
                    File.Replace(tmpTarget, StoreSettingsDatPath, null);
                }
                else
                {
                    File.Move(tmpTarget, StoreSettingsDatPath);
                }
            }
            catch
            {
                // Fallback if File.Replace hits transient lock
                File.Copy(snapSettings, StoreSettingsDatPath, true);
                try { if (File.Exists(tmpTarget)) File.Delete(tmpTarget); } catch { }
            }

            // 3. Merge/restore TokenBroker cache files (copy missing or older .tbres from snapshot)
            string tbSrc = Path.Combine(snapshotDir, "TokenBrokerCache");
            if (Directory.Exists(tbSrc))
            {
                Directory.CreateDirectory(StoreTokenBrokerCacheDir);
                foreach (string srcFile in Directory.GetFiles(tbSrc, "*.tbres"))
                {
                    try
                    {
                        string dstFile = Path.Combine(StoreTokenBrokerCacheDir, Path.GetFileName(srcFile));
                        if (!File.Exists(dstFile))
                        {
                            File.Copy(srcFile, dstFile, true);
                        }
                    }
                    catch { }
                }
            }

            // 4. Set HKCU\Software\Microsoft\Windows\CurrentVersion\Store\PrimaryWebAccountId
            using (var key = Registry.CurrentUser.CreateSubKey(StoreRegSubKey))
            {
                if (key != null)
                {
                    if (!string.IsNullOrEmpty(webAccountId))
                    {
                        key.SetValue(PrimaryWebAccountIdValue, webAccountId, RegistryValueKind.String);
                    }
                    else
                    {
                        key.DeleteValue(PrimaryWebAccountIdValue, false);
                    }
                }
            }
        }

        public static void ApplyWindowsRegion(int geoId, string geoCode)
        {
            if (geoId <= 0) return;
            try
            {
                SetUserGeoID(geoId);
                if (!string.IsNullOrEmpty(geoCode))
                {
                    try { SetUserGeoName(geoCode); } catch { }
                }
            }
            catch { }

            try
            {
                using (var key = Registry.CurrentUser.CreateSubKey(GeoRegSubKey))
                {
                    if (key != null)
                    {
                        key.SetValue("Nation", geoId.ToString(), RegistryValueKind.String);
                        if (!string.IsNullOrEmpty(geoCode))
                        {
                            key.SetValue("Name", geoCode, RegistryValueKind.String);
                        }
                    }
                }
            }
            catch { }
        }

        public static void DeleteProfile(AppConfig config, StoreProfile profile)
        {
            if (profile == null) return;
            config.Profiles.Remove(profile);
            SaveConfig(config);

            string dir = GetProfileDir(profile.ProfileId);
            if (Directory.Exists(dir))
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        public static void OpenMicrosoftStore()
        {
            Process.Start(new ProcessStartInfo("ms-windows-store://home") { UseShellExecute = true });
        }

        public static void OpenXboxApp()
        {
            Process.Start(new ProcessStartInfo("explorer.exe", @"shell:AppsFolder\Microsoft.GamingApp_8wekyb3d8bbwe!Microsoft.Xbox.App")
            {
                UseShellExecute = true
            });
        }

        public static void RestartOrLaunchXboxApp()
        {
            string[] xboxUiProcs = new string[] { "XboxPcApp", "XboxPcAppFT", "XboxPcAppCE" };
            foreach (string name in xboxUiProcs)
            {
                foreach (var p in Process.GetProcessesByName(name))
                {
                    try { p.CloseMainWindow(); } catch { }
                }
            }

            Thread.Sleep(500);

            foreach (string name in xboxUiProcs)
            {
                foreach (var p in Process.GetProcessesByName(name))
                {
                    try
                    {
                        p.Kill();
                        p.WaitForExit(1000);
                    }
                    catch { }
                }
            }

            Thread.Sleep(300);
            OpenXboxApp();
        }

        public static void OpenWindowsEmailAccountsSettings()
        {
            Process.Start(new ProcessStartInfo("ms-settings:emailandaccounts") { UseShellExecute = true });
        }

        public static void OpenMicrosoftSecurityPage()
        {
            Process.Start(new ProcessStartInfo("https://account.microsoft.com/security") { UseShellExecute = true });
        }

        public static string FormatGeoDisplay(int geoId, string code)
        {
            if (geoId <= 0) return Strings.T("跟随系统", "System Default");
            foreach (var r in CommonRegions)
            {
                if (r.GeoId == geoId) return string.Format("{0} ({1})", r.DisplayName, r.Code);
            }
            if (!string.IsNullOrEmpty(code)) return string.Format("{0} (GeoId {1})", code, geoId);
            return "GeoId " + geoId;
        }
    }
}
