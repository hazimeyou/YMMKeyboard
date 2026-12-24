global using System;
global using System.IO;
global using System.Diagnostics;
global using System.IO.Compression;
global using System.Text.Json;
global using System.ComponentModel;
global using System.Runtime.CompilerServices;
global using System.Linq;
global using System.Collections.Generic;
global using System.Windows.Input;
global using System.Windows;
global using System.Windows.Controls;
global using Microsoft.Win32;
global using System.Threading.Tasks;
global using System.Reflection;
global using System.Diagnostics.CodeAnalysis;
global using YukkuriMovieMaker.Commons;
global using YukkuriMovieMaker.Plugin;
using YMMKeyboardPlugin.Actions;
#if NET11_0_OR_GREATER
using YukkuriMovieMaker.Plugin.Update;
#endif
using YMMKeyboardPlugin.Key;
using YMMKeyboardPlugin.Logging;
using YMMKeyboardPlugin.Views;

namespace YMMKeyboardPlugin.Plugin
{
    public sealed class MyToolPlugin : IToolPlugin, IDisposable
    {
        public string Name => "キーボードプラグイン";
        public Type ViewModelType => typeof(KeyboardAction);
        public Type ViewType => typeof(KeyboardView);
#if NET11_0_OR_GREATER
        // YMM4 4.58 reads this through IPlugin. The host owns checks and downloads.
        public IPluginUpdater Updater { get; } =
            new GitHubReleasesPluginUpdater<MyToolPlugin>("hazimeyou", "YMMKeyboard");
#endif

        private Keymacro? keymacro;
        private bool disposed;

        public MyToolPlugin()
            : this(CreateKeymacro())
        {
        }

        private static Keymacro CreateKeymacro()
        {
            // Keymacro logs its construction, so reset before creating it.
            PluginLogger.ResetOnStartup();
            return new Keymacro();
        }

        internal MyToolPlugin(Keymacro keymacro)
        {
            try
            {
                PluginLogger.Info("MyToolPlugin", "Starting keyboard input.");
                Debug.WriteLine("[MyToolPlugin] Constructor START");
                this.keymacro = keymacro;
                keymacro.Initialize();
                if (System.Windows.Application.Current is { } app)
                    app.Dispatcher.ShutdownStarted += OnShutdown;
                YMMKeyboardLogger.PluginLoaded();
                PluginLogger.Info("MyToolPlugin", "Constructor END");
                Debug.WriteLine("[MyToolPlugin] Constructor END");
            }
            catch (Exception ex)
            {
                keymacro.Dispose();
                this.keymacro = null;
                PluginLogger.Error("MyToolPlugin", "Constructor Exception", ex);
                YMMKeyboardLogger.Error("Exception", "MyToolPlugin constructor failed.", ex);
                Debug.WriteLine($"[MyToolPlugin] Constructor Exception: {ex}");
                MessageBox.Show($"USB 接続または HID / Legacy COM 診断設定を確認してください。\n{ex}", "キーボードプラグイン");
            }
        }

        private void OnShutdown(object? sender, EventArgs e) => Dispose();

        public void Dispose()
        {
            if (disposed)
                return;

            disposed = true;
            if (System.Windows.Application.Current is { } app)
                app.Dispatcher.ShutdownStarted -= OnShutdown;
            PluginLogger.Info(nameof(MyToolPlugin), "Dispose started.");
            keymacro?.Dispose();
            keymacro = null;
            PluginLogger.Info(nameof(MyToolPlugin), "Dispose completed.");
        }
    }
}
