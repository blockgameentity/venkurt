using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

// ReSharper disable MemberHidesStaticFromOuterClass
// ReSharper disable InconsistentNaming
// ReSharper disable UnusedMember.Global

namespace venkurt;

internal static class Constants
{
    /// <summary>
    /// By default, venkurt automatically downloads dependencies, builds the repository, etc. This can be super annoying on startup, even for the end user, so there is this check mainly for testing.
    /// </summary>
    public const bool DontBuild = false;

    public static class Directory
    {
        public static readonly string Work =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "venkurt");

        public static readonly string Vendor = Path.Combine(Work, "vendor");
        public static readonly string Main = Path.Combine(Work, "main");
    }

    public static readonly string Config = Path.Combine(Directory.Work, "config.toml");

    public static class Plugins
    {
        /// <summary>
        /// There are currently three types of folder structures when it comes to third-party Vencord plugins.
        /// <para>1. A repository with more than one plugin, a pack of plugins e.g. Luna's userplugins.</para>
        /// 2. A repository, e.g. any of Syncxv's plugins.
        /// <para>3. Fork of Vencord, usually plugins that got rejected or have not gotten an updated review for their PR.</para>
        /// </summary>
        public static class UrlCollection
        {
            // $PLUGIN is tied to the Names class
            public static Dictionary<string, string> PluginsSparse = new()
            {
                {"https://github.com/philhk/Vencord.git", "$PLUGIN"},
                // codeberg is annoying. its blocked in some countries and it doesnt have 99.9% uptime
                //{"https://codeberg.org/lunaa/userPlugins.git", "bannersEverywhere"},
                {"https://github.com/ImSkully/Vencord.git", "src/plugins/ToastNotifications"}
            };
            public static List<string> Plugins =
            [
                "https://github.com/Syncxv/vc-gif-collections.git",
                "https://github.com/Syncxv/vc-message-logger-enhanced.git",
                "https://github.com/Syncxv/vc-timezones.git"
            ];
        }

        #if RELEASE
        public static string MainRepository = "https://github.com/blockgameentity/venkurt.git";
        #endif

        public static class Names
        {
            public static readonly string[] philhk =
            [
                "src/plugins/betterMicrophone.desktop",
                "src/plugins/betterScreenshare.desktop",
                "src/plugins/philsPluginLibrary"
            ];
        }

        public static readonly Dictionary<string, long> KnownDevs = new()
        {
            { "Skully", 150298098516754432 },
            { "desu", 526331463709360141 },
            { "walrus", 305317288775778306 }
        };
    }

    /// <summary>
    /// Key is the command or name of the requirement.
    /// Value is where the real executable is located in the folder structure when downloading.
    /// </summary>
    public static readonly Dictionary<string, string> Requirements = new()
    {
        { "bun", "zip name" }
    };

    public static class CliInstaller
    {
        public const string Url = "https://github.com/Vencord/Installer/releases/latest/download/VencordInstallerCli.exe";
        public static readonly string FilePath = Path.Combine(Directory.Vendor, "VencordInstallerCli.exe");
        public static readonly Dictionary<string, string> EnvVars = new()
        {
            { "VENCORD_DEV_INSTALL", "1" },
            { "VENCORD_USER_DATA_DIR", Directory.Main }
        };
    }

    public const string AppGuid = "9d029901-fa07-4cff-8282-1de5a75915c3";
}