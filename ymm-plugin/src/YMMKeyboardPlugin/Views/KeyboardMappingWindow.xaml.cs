using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using YMMKeyboardPlugin.Actions;
using YMMKeyboardPlugin.Mapping;
using YMMKeyboardPlugin.Logging;
using YMMKeyboardPlugin.Models;
using YMMKeyboardPlugin.Settings;
using YukkuriMovieMaker.Settings;

namespace YMMKeyboardPlugin.Views
{
    public partial class KeyboardMappingWindow : Window
    {
        private const string UiScopeLabel = "UIキーボード";

        private readonly YMMKeyboardSettings settings;
        private readonly ObservableCollection<SwitchAssignmentItem> items = new();
        private readonly ObservableCollection<string> scopeOptions = new();
        private readonly ObservableCollection<string> categoryOptions = new();
        private readonly ObservableCollection<ActionDefinition> actionOptions = new();
        private readonly ObservableCollection<string> templateOptions = new();
        private readonly HashSet<string> selectedCombination = new(StringComparer.OrdinalIgnoreCase);
        private string currentScope = UiScopeLabel;
        private SwitchAssignmentItem? selectedAssignment;
        private ActionDefinition? selectedActionDefinition;
        private bool isUpdatingSelection;

        public KeyboardMappingWindow()
        {
            settings = YMMKeyboardSettings.Current;
            InitializeComponent();
            ScopeComboBox.ItemsSource = scopeOptions;
            CategoryComboBox.ItemsSource = categoryOptions;
            ActionComboBox.ItemsSource = actionOptions;
            ActionComboBox.DisplayMemberPath = nameof(ActionDefinition.DisplayName);
            TemplateComboBox.ItemsSource = templateOptions;
            LoadCategories();
            LoadScopes();
        }

        private bool IsComboMode => ComboModeCheckBox.IsChecked == true;

        private static bool IsUiScope(string scope)
        {
            return string.Equals(scope, UiScopeLabel, StringComparison.OrdinalIgnoreCase);
        }

        private void LoadCategories()
        {
            categoryOptions.Clear();
            foreach (var category in ActionCatalog.Categories)
                categoryOptions.Add(ActionCatalog.GetDisplayCategoryName(category));
        }

        private void LoadActionsForCategory(ActionCategory category, ActionDefinition? preferred = null)
        {
            actionOptions.Clear();
            if (category == ActionCategory.ToolBox)
                StatusTextBlock.Text = Integration.ToolBox.ToolBoxCommandCatalog.FindCompatibleAssembly() is not null
                    ? "ToolBox v3 専用サービスを検出しました。テスト実行で編集が行われる場合があります。"
                    : "ToolBox は一覧と割り当てのみ対応。編集操作は実行されません。";

            foreach (var definition in ActionCatalog.GetDefinitions(category))
                actionOptions.Add(definition);

            if (preferred is not null && !actionOptions.Any(option =>
                    string.Equals(option.Id, preferred.Id, StringComparison.Ordinal)))
            {
                actionOptions.Add(preferred);
            }

            selectedActionDefinition = preferred is null
                ? null
                : actionOptions.FirstOrDefault(option => string.Equals(option.Id, preferred.Id, StringComparison.Ordinal));

            ActionComboBox.SelectedItem = selectedActionDefinition;
        }

        private static ActionDefinition? ResolveDefinition(ButtonConfig config)
        {
            return ActionCatalog.Resolve(config)
                ?? ActionCatalog.FindByLegacyName(config.ActionName);
        }

        private static bool IsRemovedAction(ButtonConfig config)
        {
            return ActionCatalog.IsRemovedAction(config.ActionId, config.ActionName);
        }

        private static string GetStatusDisplay(ButtonConfig config, ActionDefinition? definition)
        {
            if (definition is not null)
                return definition.SupportStatusDisplayName;

            return IsRemovedAction(config)
                ? "削除済み / 未対応"
                : "未設定";
        }

        private ActionDefinition? GetSelectedDefinition()
        {
            return ActionComboBox.SelectedItem as ActionDefinition
                ?? selectedActionDefinition;
        }

        private void SetCategorySelection(ActionCategory category)
        {
            var categoryName = ActionCatalog.GetDisplayCategoryName(category);
            if (!categoryOptions.Contains(categoryName))
                categoryOptions.Add(categoryName);

            CategoryComboBox.SelectedItem = categoryName;
        }

        private void LoadScopes()
        {
            scopeOptions.Clear();
            scopeOptions.Add(UiScopeLabel);

            foreach (var uid in settings.GetKnownDeviceUids())
                scopeOptions.Add(uid);

            currentScope = UiScopeLabel;
            ScopeComboBox.Text = currentScope;
            LoadAssignments(currentScope);
            StatusTextBlock.Text = "UIキーボードの割り当てを編集中です。";
        }

        private void LoadAssignments(string scope)
        {
            items.Clear();
            foreach (var item in SwitchLayout.All)
            {
                var config = IsUiScope(scope)
                    ? settings.GetUiButtonConfig(item.SwitchName)
                    : settings.GetDeviceButtonConfig(scope, item.SwitchName);
                var definition = ResolveDefinition(config);

                items.Add(new SwitchAssignmentItem
                {
                    SwitchName = item.SwitchName,
                    SelectedActionName = definition?.DisplayName
                        ?? (IsRemovedAction(config)
                            ? ActionCatalog.GetRemovedActionDisplayName(config.ActionId, config.ActionName)
                            : MappingConverter.NormalizeActionName(config.ActionName)),
                    SelectedActionCategory = definition is null ? string.Empty : definition.Category.ToString(),
                    SelectedActionId = definition?.Id ?? string.Empty,
                    Parameter = config.Parameter,
                });
            }

            selectedCombination.Clear();
            selectedAssignment = items.FirstOrDefault();
            LoadCurrentSelection();
            RefreshKeyboardButtons();
        }

        private void SaveCurrentSelection()
        {
            if (isUpdatingSelection)
                return;
            if (GetSelectedDefinition() is null) return;

            if (IsComboMode)
            {
                if (selectedCombination.Count < 2)
                    return;

                var combinationKey = SwitchLayout.NormalizeCombination(selectedCombination);
                var config = CreateConfigFromEditor();
                if (IsUiScope(currentScope))
                    settings.SetUiComboButtonConfig(combinationKey, config);
                else
                    settings.SetDeviceComboButtonConfig(currentScope, combinationKey, config);
                return;
            }

            if (selectedAssignment is null)
                return;

            var definition = GetSelectedDefinition();
            if (definition is not null)
            {
                selectedAssignment.SelectedActionName = definition.DisplayName;
                selectedAssignment.SelectedActionCategory = definition.Category.ToString();
                selectedAssignment.SelectedActionId = definition.Id;
            }
            selectedAssignment.Parameter = GetEditedParameter();

            var singleConfig = CreateConfigFromEditor();
            if (IsUiScope(currentScope))
                settings.SetUiButtonConfig(selectedAssignment.SwitchName, singleConfig);
            else
                settings.SetDeviceButtonConfig(currentScope, selectedAssignment.SwitchName, singleConfig);
        }

        private ButtonConfig CreateConfigFromEditor()
        {
            var definition = GetSelectedDefinition();
            return new ButtonConfig
            {
                ActionName = definition?.DisplayName ?? MappingConverter.NormalizeActionName(ActionComboBox.SelectedItem as string),
                ActionCategory = definition?.Category.ToString() ?? string.Empty,
                ActionId = definition?.Id ?? string.Empty,
                Parameter = GetEditedParameter(),
            };
        }

        private void LoadCurrentSelection()
        {
            isUpdatingSelection = true;

            if (IsComboMode)
                LoadCombinationSelection();
            else
                LoadSingleSelection();

            isUpdatingSelection = false;
            UpdateYmmtParameterUi();
            RefreshKeyboardButtons();
        }

        private void LoadSingleSelection()
        {
            if (selectedAssignment is null)
            {
                SelectedSwitchTextBlock.Text = "未選択";
                CategoryComboBox.SelectedItem = null;
                ActionComboBox.SelectedItem = null;
                ParameterTextBox.Text = string.Empty;
                SelectionHintTextBlock.Text = "キーを選ぶとここに設定内容が表示されます。";
                return;
            }

            SelectedSwitchTextBlock.Text = selectedAssignment.SwitchName;
            var definition = ResolveDefinition(CreateAssignmentConfig(selectedAssignment));
            if (definition is not null)
            {
                LoadActionsForCategory(definition.Category, definition);
                SetCategorySelection(definition.Category);
            }
            else
            {
                CategoryComboBox.SelectedItem = null;
                actionOptions.Clear();
                selectedActionDefinition = null;
            }
            ParameterTextBox.Text = selectedAssignment.Parameter;
            RestoreTemplateUiFromParameter(selectedAssignment.Parameter);
            UpdateSelectionHint();
        }

        private void LoadCombinationSelection()
        {
            if (selectedCombination.Count == 0)
            {
                SelectedSwitchTextBlock.Text = "未選択";
                CategoryComboBox.SelectedItem = null;
                ActionComboBox.SelectedItem = MappingConverter.NoneActionName;
                ParameterTextBox.Text = string.Empty;
                SelectionHintTextBlock.Text = "複数キー編集モードでは、2つ以上のキーを選んでください。";
                return;
            }

            SelectedSwitchTextBlock.Text = SwitchLayout.FormatCombination(selectedCombination);
            if (selectedCombination.Count < 2)
            {
                CategoryComboBox.SelectedItem = null;
                ActionComboBox.SelectedItem = MappingConverter.NoneActionName;
                ParameterTextBox.Text = string.Empty;
                SelectionHintTextBlock.Text = "あと1つ以上キーを選ぶと、組み合わせの設定を編集できます。";
                return;
            }

            var combinationKey = SwitchLayout.NormalizeCombination(selectedCombination);
            var config = IsUiScope(currentScope)
                ? settings.GetUiComboButtonConfig(combinationKey)
                : settings.GetDeviceComboButtonConfig(currentScope, combinationKey);

            var definition = ResolveDefinition(config);
            if (definition is not null)
            {
                LoadActionsForCategory(definition.Category, definition);
                SetCategorySelection(definition.Category);
            }
            else
            {
                CategoryComboBox.SelectedItem = null;
                actionOptions.Clear();
                selectedActionDefinition = null;
            }
            ParameterTextBox.Text = config.Parameter;
            RestoreTemplateUiFromParameter(config.Parameter);
            UpdateSelectionHint();
        }

        private void UpdateSelectionHint()
        {
            if (IsComboMode)
            {
                var selectedText = selectedCombination.Count == 0
                    ? "なし"
                    : SwitchLayout.FormatCombination(selectedCombination);
                var parameterText = string.IsNullOrWhiteSpace(ParameterTextBox.Text) ? "なし" : ParameterTextBox.Text;
                var categoryText = CategoryComboBox.SelectedItem?.ToString() ?? "なし";
                var actionDefinition = GetSelectedDefinition();
                var actionText = actionDefinition?.DisplayName ?? ActionComboBox.SelectedItem?.ToString() ?? MappingConverter.NoneActionName;
                var statusText = actionDefinition?.SupportStatusDisplayName ?? "未設定";
                SelectionHintTextBlock.Text =
                    $"組み合わせ: {selectedText}\nカテゴリ: {categoryText}\n動作: {actionText}\n対応: {statusText}\nパラメータ: {parameterText}";
                return;
            }

            if (selectedAssignment is null)
            {
                SelectionHintTextBlock.Text = "キーを選ぶとここに設定内容が表示されます。";
                return;
            }

            var singleParameter = string.IsNullOrWhiteSpace(selectedAssignment.Parameter)
                ? "なし"
                : selectedAssignment.Parameter;

            var categoryTextSingle = selectedAssignment.SelectedActionCategory;
            var statusTextSingle = GetStatusDisplay(CreateAssignmentConfig(selectedAssignment), GetSelectedDefinition());
            SelectionHintTextBlock.Text =
                $"選択中: {selectedAssignment.SwitchName}\nカテゴリ: {categoryTextSingle}\n動作: {selectedAssignment.SelectedActionName}\n対応: {statusTextSingle}\nパラメータ: {singleParameter}";
        }

        private void RefreshKeyboardButtons()
        {
            var filter = FilterTextBox.Text?.Trim();
            var itemsBySwitch = items.ToDictionary(item => item.SwitchName, StringComparer.OrdinalIgnoreCase);
            foreach (var button in FindKeyboardButtons(KeyboardSurfaceGrid))
            {
                var switchName = button.Tag as string ?? string.Empty;
                if (!itemsBySwitch.TryGetValue(switchName, out var assignment))
                    continue;

                var isSelected = IsComboMode
                    ? selectedCombination.Contains(switchName)
                    : selectedAssignment?.SwitchName == switchName;
                var matchesFilter = string.IsNullOrWhiteSpace(filter)
                    || switchName.Contains(filter, StringComparison.OrdinalIgnoreCase)
                    || GetActionDisplayName(assignment.SelectedActionName).Contains(filter, StringComparison.OrdinalIgnoreCase);

                button.Visibility = isSelected || matchesFilter ? Visibility.Visible : Visibility.Collapsed;
                if (isSelected)
                {
                    button.Background = SystemColors.HighlightBrush;
                    button.BorderBrush = SystemColors.HighlightBrush;
                    button.Foreground = SystemColors.HighlightTextBrush;
                }
                else
                {
                    button.ClearValue(Control.BackgroundProperty);
                    button.ClearValue(Control.BorderBrushProperty);
                    button.ClearValue(Control.ForegroundProperty);
                }

                button.Content = CreateButtonContent(switchName, assignment);
            }
        }

        private static object CreateButtonContent(string switchName, SwitchAssignmentItem assignment)
        {
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock
            {
                Text = switchName switch { "SW36" => "SW36 右", "SW37" => "SW37 左", _ => switchName },
                FontFamily = new FontFamily("Consolas"),
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = SystemColors.ControlDarkDarkBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
            });
            panel.Children.Add(new TextBlock
            {
                Text = GetActionDisplayName(assignment.SelectedActionName),
                Margin = new Thickness(0, 4, 0, 0),
                FontSize = 10,
                Foreground = SystemColors.ControlDarkDarkBrush,
                Opacity = 0.75,
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
            });
            return panel;
        }

        private static string GetActionDisplayName(string actionName)
        {
            if (string.IsNullOrWhiteSpace(actionName) || actionName == MappingConverter.NoneActionName)
                return "未設定";

            return actionName;
        }

        private static ButtonConfig CreateAssignmentConfig(SwitchAssignmentItem assignment)
        {
            return new ButtonConfig
            {
                ActionName = assignment.SelectedActionName,
                ActionCategory = assignment.SelectedActionCategory,
                ActionId = assignment.SelectedActionId,
                Parameter = assignment.Parameter,
            };
        }

        private static IEnumerable<Button> FindKeyboardButtons(DependencyObject root)
        {
            var count = VisualTreeHelper.GetChildrenCount(root);
            for (var i = 0; i < count; i++)
            {
                var child = VisualTreeHelper.GetChild(root, i);
                if (child is Button button && button.Tag is string)
                    yield return button;

                foreach (var nested in FindKeyboardButtons(child))
                    yield return nested;
            }
        }

        private void OpenScope_OnClick(object sender, RoutedEventArgs e)
        {
            var scope = ScopeComboBox.Text?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(scope))
            {
                StatusTextBlock.Text = "対象を入力してください。";
                return;
            }

            if (!IsUiScope(scope))
            {
                settings.RegisterKnownDeviceUid(scope);
                if (!scopeOptions.Contains(scope))
                    scopeOptions.Add(scope);
            }
            else
            {
                scope = UiScopeLabel;
            }

            currentScope = scope;
            ScopeComboBox.Text = scope;
            LoadAssignments(scope);
            StatusTextBlock.Text = IsUiScope(scope)
                ? "UIキーボードの割り当てを編集中です。"
                : $"実機 UID {scope} の割り当てを編集中です。";
        }

        private void ComboModeCheckBox_OnChanged(object sender, RoutedEventArgs e)
        {
            if (IsComboMode)
            {
                selectedCombination.Clear();
                if (selectedAssignment is not null)
                    selectedCombination.Add(selectedAssignment.SwitchName);
            }
            else
            {
                var fallbackSwitch = selectedCombination.FirstOrDefault() ?? items.FirstOrDefault()?.SwitchName;
                selectedCombination.Clear();
                selectedAssignment = items.FirstOrDefault(item => item.SwitchName == fallbackSwitch)
                    ?? items.FirstOrDefault();
            }

            LoadCurrentSelection();
        }

        private void SwitchButton_OnClick(object sender, RoutedEventArgs e)
        {
            if (sender is not Button button || button.Tag is not string switchName)
                return;

            if (IsComboMode)
            {
                if (!selectedCombination.Add(switchName))
                    selectedCombination.Remove(switchName);
            }
            else
            {
                selectedAssignment = items.FirstOrDefault(item => item.SwitchName == switchName);
            }

            LoadCurrentSelection();
        }

        private void ActionComboBox_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (isUpdatingSelection)
                return;

            SaveCurrentSelection();

            selectedActionDefinition = GetSelectedDefinition();
            if (!IsComboMode && selectedAssignment is not null)
            {
                if (selectedActionDefinition is not null)
                {
                    selectedAssignment.SelectedActionName = selectedActionDefinition.DisplayName;
                    selectedAssignment.SelectedActionCategory = selectedActionDefinition.Category.ToString();
                    selectedAssignment.SelectedActionId = selectedActionDefinition.Id;
                }
            }

            UpdateSelectionHint();
            UpdateYmmtParameterUi();
            RefreshKeyboardButtons();
        }

        private void CategoryComboBox_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (isUpdatingSelection)
                return;

            var categoryName = CategoryComboBox.SelectedItem as string;
            if (string.IsNullOrWhiteSpace(categoryName))
                return;

            var category = ActionCatalog.ParseCategory(categoryName);
            isUpdatingSelection = true;
            try
            {
                LoadActionsForCategory(category);
            }
            finally
            {
                isUpdatingSelection = false;
            }

            UpdateSelectionHint();
            UpdateYmmtParameterUi();
        }

        private void ParameterTextBox_OnTextChanged(object sender, TextChangedEventArgs e)
        {
            if (isUpdatingSelection)
                return;

            SaveCurrentSelection();

            if (!IsComboMode && selectedAssignment is not null)
                selectedAssignment.Parameter = ParameterTextBox.Text;

            UpdateSelectionHint();
        }

        private void TestSelectedButton_OnClick(object sender, RoutedEventArgs e)
        {
            if (IsComboMode)
            {
                if (selectedCombination.Count < 2)
                    return;

                var result = MappingConverter.ExecuteConfiguredAction(
                    CreateConfigFromEditor(),
                    SwitchLayout.NormalizeCombination(selectedCombination),
                    currentScope);
                ShowTestExecutionResult(result);
                return;
            }

            if (selectedAssignment is null)
                return;

            var singleResult = MappingConverter.ExecuteConfiguredAction(
                CreateConfigFromEditor(),
                selectedAssignment.SwitchName,
                currentScope);
            ShowTestExecutionResult(singleResult);
        }

        private int testSequence;

        private async void ShowTestExecutionResult(ActionExecutionResult result)
        {
            int sequence = ++testSequence;
            StatusTextBlock.Text = $"テスト実行: {result.Status} - {result.Message}";
            if (result.Completion is not { } completion) return;
            var completed = await completion;
            if (sequence == testSequence)
                StatusTextBlock.Text = $"テスト実行: {completed.Status} - {completed.Message}";
        }

        private void CloseButton_OnClick(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void BrowseYmmtButton_OnClick(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = ".ymmtファイルを選択",
                Filter = "YMM Template (*.ymmt)|*.ymmt|All Files (*.*)|*.*",
                CheckFileExists = true,
                Multiselect = false,
            };

            var current = ParameterTextBox.Text?.Trim();
            if (!string.IsNullOrWhiteSpace(current))
            {
                try
                {
                    var fullPath = Path.GetFullPath(current.Trim('"'));
                    if (File.Exists(fullPath))
                    {
                        dialog.InitialDirectory = Path.GetDirectoryName(fullPath);
                        dialog.FileName = Path.GetFileName(fullPath);
                    }
                }
                catch (Exception ex)
                {
                    PluginLogger.Warn("KeyboardMappingWindow", $"Ignored invalid template path: {current} ({ex.Message})");
                    // ignore invalid path and keep default dialog location
                }
            }

            if (dialog.ShowDialog(this) == true)
                ParameterTextBox.Text = dialog.FileName;
        }

        private void UpdateYmmtParameterUi()
        {
            if (YmmtBrowseButton is null || TemplateParameterPanel is null || ParameterTextBox is null)
                return;

            var previousUpdatingSelection = isUpdatingSelection;
            isUpdatingSelection = true;
            try
            {
                var selectedAction = GetSelectedDefinition()?.DisplayName ?? ActionComboBox.SelectedItem?.ToString();
                var isYmmtAction = string.Equals(
                    MappingConverter.NormalizeActionName(selectedAction),
                    MappingConverter.LoadYmmtCatalogActionName,
                    StringComparison.Ordinal);

                var hasTemplateSelection = isYmmtAction && templateOptions.Count > 0;
                var preferTemplateMode = IsTemplateParameter(ParameterTextBox.Text) || string.IsNullOrWhiteSpace(ParameterTextBox.Text);

                YmmtBrowseButton.Visibility = isYmmtAction && (!hasTemplateSelection || !preferTemplateMode) ? Visibility.Visible : Visibility.Collapsed;
                TemplateParameterPanel.Visibility = hasTemplateSelection && preferTemplateMode ? Visibility.Visible : Visibility.Collapsed;
                ParameterTextBox.Visibility = hasTemplateSelection && preferTemplateMode ? Visibility.Collapsed : Visibility.Visible;

                if (isYmmtAction)
                {
                    RefreshTemplateOptions();
                    hasTemplateSelection = templateOptions.Count > 0;
                    preferTemplateMode = IsTemplateParameter(ParameterTextBox.Text) || string.IsNullOrWhiteSpace(ParameterTextBox.Text);
                    YmmtBrowseButton.Visibility = isYmmtAction && (!hasTemplateSelection || !preferTemplateMode) ? Visibility.Visible : Visibility.Collapsed;
                    TemplateParameterPanel.Visibility = hasTemplateSelection && preferTemplateMode ? Visibility.Visible : Visibility.Collapsed;
                    ParameterTextBox.Visibility = hasTemplateSelection && preferTemplateMode ? Visibility.Collapsed : Visibility.Visible;
                    if (hasTemplateSelection && TemplateComboBox.SelectedItem is null && templateOptions.Count > 0)
                        TemplateComboBox.SelectedItem = templateOptions[0];

                    if (hasTemplateSelection && preferTemplateMode)
                        ParameterTextBox.Text = BuildTemplateParameter();
                }
            }
            finally
            {
                isUpdatingSelection = previousUpdatingSelection;
            }
        }

        private void FilterTextBox_OnTextChanged(object sender, TextChangedEventArgs e)
        {
            if (isUpdatingSelection)
                return;

            RefreshKeyboardButtons();
        }

        private static bool IsTemplateModeAction(string? actionName)
        {
            return string.Equals(
                MappingConverter.NormalizeActionName(actionName),
                MappingConverter.LoadYmmtCatalogActionName,
                StringComparison.Ordinal);
        }

        private static bool IsTemplateParameter(string? parameter)
        {
            if (string.IsNullOrWhiteSpace(parameter))
                return false;
            return parameter.Contains("template=", StringComparison.OrdinalIgnoreCase)
                   || parameter.Contains("name=", StringComparison.OrdinalIgnoreCase);
        }

        private string GetEditedParameter()
        {
            if (!IsTemplateModeAction(GetSelectedDefinition()?.DisplayName))
                return ParameterTextBox.Text;
            if (TemplateParameterPanel.Visibility != Visibility.Visible)
                return ParameterTextBox.Text;
            return BuildTemplateParameter();
        }

        private string BuildTemplateParameter()
        {
            var template = TemplateComboBox.SelectedItem as string;
            if (string.IsNullOrWhiteSpace(template))
                return ParameterTextBox.Text;
            var apply = TemplateApplyCheckBox.IsChecked == true ? "true" : "false";
            var layer = ParseLayerOrDefault(TemplateLayerTextBox.Text, 1);
            return $"template={template};apply={apply};layer={layer}";
        }

        private void RefreshTemplateOptions()
        {
            templateOptions.Clear();
            try
            {
                var templates = ItemSettings.Default?.Templates;
                if (templates is null)
                    return;
                foreach (var template in templates
                    .Select(t => t.Name)
                    .Where(n => !string.IsNullOrWhiteSpace(n))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(n => n, StringComparer.OrdinalIgnoreCase))
                {
                    templateOptions.Add(template);
                }
            }
            catch (Exception ex)
            {
                PluginLogger.Warn("KeyboardMappingWindow", $"Template list refresh failed: {ex.Message}");
                // keep fallback textbox mode
            }
        }

        private void RestoreTemplateUiFromParameter(string parameter)
        {
            if (string.IsNullOrWhiteSpace(parameter))
                return;

            var raw = parameter.Trim();
            var tokens = raw.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var token in tokens)
            {
                var kv = token.Split('=', 2, StringSplitOptions.TrimEntries);
                if (kv.Length != 2)
                    continue;
                var key = kv[0];
                var val = kv[1].Trim('"');
                if (key.Equals("template", StringComparison.OrdinalIgnoreCase) || key.Equals("name", StringComparison.OrdinalIgnoreCase))
                {
                    if (templateOptions.Count > 0 && templateOptions.Contains(val))
                        TemplateComboBox.SelectedItem = val;
                    else
                        TemplateComboBox.Text = val;
                }
                else if (key.Equals("apply", StringComparison.OrdinalIgnoreCase) || key.Equals("insert", StringComparison.OrdinalIgnoreCase))
                {
                    TemplateApplyCheckBox.IsChecked =
                        val.Equals("1", StringComparison.OrdinalIgnoreCase) ||
                        val.Equals("true", StringComparison.OrdinalIgnoreCase) ||
                        val.Equals("yes", StringComparison.OrdinalIgnoreCase);
                }
                else if (key.Equals("layer", StringComparison.OrdinalIgnoreCase) && int.TryParse(val, out var layer))
                {
                    TemplateLayerTextBox.Text = Math.Max(0, layer).ToString();
                }
            }
        }

        private void TemplateComboBox_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (isUpdatingSelection)
                return;
            if (!IsTemplateModeAction(GetSelectedDefinition()?.DisplayName))
                return;

            ParameterTextBox.Text = BuildTemplateParameter();
            UpdateSelectionHint();
        }

        private void TemplateApplyCheckBox_OnChanged(object sender, RoutedEventArgs e)
        {
            if (isUpdatingSelection)
                return;
            if (!IsTemplateModeAction(GetSelectedDefinition()?.DisplayName))
                return;

            ParameterTextBox.Text = BuildTemplateParameter();
            UpdateSelectionHint();
        }

        private void TemplateLayerTextBox_OnTextChanged(object sender, TextChangedEventArgs e)
        {
            if (isUpdatingSelection)
                return;
            if (!IsTemplateModeAction(GetSelectedDefinition()?.DisplayName))
                return;

            var normalized = ParseLayerOrDefault(TemplateLayerTextBox.Text, 1).ToString();
            if (!string.Equals(TemplateLayerTextBox.Text, normalized, StringComparison.Ordinal))
            {
                var caret = TemplateLayerTextBox.CaretIndex;
                TemplateLayerTextBox.Text = normalized;
                TemplateLayerTextBox.CaretIndex = Math.Min(caret, TemplateLayerTextBox.Text.Length);
            }

            ParameterTextBox.Text = BuildTemplateParameter();
            UpdateSelectionHint();
        }

        private static int ParseLayerOrDefault(string? text, int fallback)
        {
            if (!int.TryParse(text, out var layer))
                return fallback;
            return Math.Max(0, layer);
        }


    }
}
