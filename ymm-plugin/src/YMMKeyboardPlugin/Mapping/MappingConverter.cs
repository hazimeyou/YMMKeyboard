using System.Windows;
using YMMKeyboardPlugin.Actions;
using YMMKeyboardPlugin.Diagnostics;
using YMMKeyboardPlugin.Key;
using YMMKeyboardPlugin.Logging;
using YMMKeyboardPlugin.Models;
using YMMKeyboardPlugin.Settings;

namespace YMMKeyboardPlugin.Mapping
{
    public static class MappingConverter
    {
        public const string NoneActionName = "なし";
        public const string TestEventActionName = "テストイベント";
        public const string PlusSeekFrameActionName = "シークバーを進める";
        public const string MinusSeekFrameActionName = "シークバーを戻す";
        public const string LoadYmmtCatalogActionName = "YMMT読み込み";
        public const string KeyAActionName = "A";
        public const string SpaceActionName = "Space";
        private static readonly HashSet<string> warnedUnknownActions = new(StringComparer.Ordinal);

        public static IReadOnlyList<string> AvailableActions { get; } = BuildAvailableActions();

        private static IReadOnlyList<string> BuildAvailableActions()
        {
            return ActionCatalog.Definitions
                .Select(def => def.DisplayName)
                .Prepend(NoneActionName)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public static void ExecuteUiSwitch(string switchName)
        {
            var config = YMMKeyboardSettings.Current.GetUiButtonConfig(switchName);
            ExecuteAction(config.ActionName, config.Parameter, switchName, "UIキーボード");
        }

        public static void ExecuteUiCombination(IEnumerable<string> switchNames)
        {
            var combinationKey = SwitchLayout.NormalizeCombination(switchNames);
            if (string.IsNullOrWhiteSpace(combinationKey))
                return;

            var config = YMMKeyboardSettings.Current.GetUiComboButtonConfig(combinationKey);
            ExecuteAction(config.ActionName, config.Parameter, combinationKey, "UIキーボード");
        }

        public static void ExecuteDeviceSwitch(string uid, string switchName, KeyEvent? input = null)
        {
            if (string.IsNullOrWhiteSpace(uid))
                return;

            var config = YMMKeyboardSettings.Current.GetDeviceButtonConfig(uid, switchName);
            if (input is not null)
                InputDiagnostics.RecordInputMapped(input, config.ActionName, $"device-switch:{uid}:{switchName}");

            ExecuteAction(config.ActionName, config.Parameter, switchName, uid, input);
        }

        public static void ExecuteAction(string actionName, string? parameter, string switchName, string sourceName, KeyEvent? input = null)
        {
            var config = new YMMKeyboardPlugin.Settings.ButtonConfig
            {
                ActionName = NormalizeActionName(actionName),
                Parameter = parameter ?? string.Empty,
            };

            if (input is not null)
                InputDiagnostics.RecordMacroResolved(input, config.ActionName, 1, string.IsNullOrWhiteSpace(config.ActionName) ? "noop" : "resolved");

            ExecuteConfiguredAction(config, switchName, sourceName, input);
        }

        public static ActionExecutionResult ExecuteConfiguredAction(YMMKeyboardPlugin.Settings.ButtonConfig config, string switchName, string sourceName, KeyEvent? input = null)
        {
            var normalized = NormalizeActionName(config.ActionName);
            config.ActionName = normalized;

            if (string.IsNullOrWhiteSpace(normalized) || string.Equals(normalized, NoneActionName, StringComparison.OrdinalIgnoreCase))
            {
                if (input is not null)
                    InputDiagnostics.RecordDispatchSkipped(input, "none", "noop", $"switch={switchName}", "no action configured");
                return ActionExecutionResult.Skipped("no action configured");
            }

            if (input is not null)
            {
                InputDiagnostics.RecordDispatchPrepared(input, "action", normalized, $"switch={switchName}; parameter={config.Parameter ?? "(null)"}");
            }

            var result = ActionExecutorRegistry.Execute(config, switchName, sourceName, input);
            if (input is not null)
            {
                if (result.Succeeded)
                    InputDiagnostics.RecordDispatchExecuted(input, "action", normalized, $"switch={switchName}; parameter={config.Parameter ?? "(null)"}", result.Message);
                else
                    InputDiagnostics.RecordDispatchFailed(input, "action", normalized, $"switch={switchName}; parameter={config.Parameter ?? "(null)"}", result.Status.ToString(), result.Exception ?? new InvalidOperationException(result.Message));
            }

            if (!result.Succeeded && warnedUnknownActions.Add(normalized))
                PluginLogger.Warn("MappingConverter", $"Action execution returned {result.Status}: {normalized}");

            return result;
        }

        public static string NormalizeActionName(string? actionName)
        {
            if (string.IsNullOrWhiteSpace(actionName))
                return NoneActionName;

            var resolvedLegacy = ActionCatalog.FindByLegacyName(actionName.Trim());
            if (resolvedLegacy is not null)
                return resolvedLegacy.DisplayName;

            return actionName.Trim() switch
            {
                "なし" => NoneActionName,
                "None" => NoneActionName,
                "テストイベント" => TestEventActionName,
                "TestEvent" => TestEventActionName,
                "テスト本番削除" => TestEventActionName, // 旧設定との互換
                "シークバーを進める" => PlusSeekFrameActionName,
                "PlusSeekFrame" => PlusSeekFrameActionName,
                "1フレーム進む" => "1フレーム進む",
                "シークバーを戻す" => MinusSeekFrameActionName,
                "MinusSeekFrame" => MinusSeekFrameActionName,
                "1フレーム戻る" => "1フレーム戻る",
                "YMMT読み込み" => LoadYmmtCatalogActionName,
                "ymmt読み込み" => LoadYmmtCatalogActionName,
                "LoadYmmtCatalog" => LoadYmmtCatalogActionName,
                "A" => KeyAActionName,
                "Space" => SpaceActionName,
                _ => actionName.Trim(),
            };
        }

        public static void SW01() => ExecuteUiSwitch("SW01");
        public static void SW02() => ExecuteUiSwitch("SW02");
        public static void SW03() => ExecuteUiSwitch("SW03");
        public static void SW04() => ExecuteUiSwitch("SW04");
        public static void SW05() => ExecuteUiSwitch("SW05");
        public static void SW06() => ExecuteUiSwitch("SW06");
        public static void SW07() => ExecuteUiSwitch("SW07");
        public static void SW08() => ExecuteUiSwitch("SW08");
        public static void SW09() => ExecuteUiSwitch("SW09");
        public static void SW10() => ExecuteUiSwitch("SW10");
        public static void SW11() => ExecuteUiSwitch("SW11");
        public static void SW12() => ExecuteUiSwitch("SW12");
        public static void SW13() => ExecuteUiSwitch("SW13");
        public static void SW14() => ExecuteUiSwitch("SW14");
        public static void SW15() => ExecuteUiSwitch("SW15");
        public static void SW16() => ExecuteUiSwitch("SW16");
        public static void SW17() => ExecuteUiSwitch("SW17");
        public static void SW18() => ExecuteUiSwitch("SW18");
        public static void SW19() => ExecuteUiSwitch("SW19");
        public static void SW20() => ExecuteUiSwitch("SW20");
        public static void SW21() => ExecuteUiSwitch("SW21");
        public static void SW22() => ExecuteUiSwitch("SW22");
        public static void SW23() => ExecuteUiSwitch("SW23");
        public static void SW24() => ExecuteUiSwitch("SW24");
        public static void SW25() => ExecuteUiSwitch("SW25");
        public static void SW26() => ExecuteUiSwitch("SW26");
        public static void SW27() => ExecuteUiSwitch("SW27");
        public static void SW28() => ExecuteUiSwitch("SW28");
        public static void SW29() => ExecuteUiSwitch("SW29");
        public static void SW30() => ExecuteUiSwitch("SW30");
        public static void SW35() => ExecuteUiSwitch("SW35");
        public static void SW36() => ExecuteUiSwitch("SW36");
        public static void SW37() => ExecuteUiSwitch("SW37");
    }
}
