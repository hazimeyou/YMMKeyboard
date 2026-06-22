using System.Collections.ObjectModel;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using YMMKeyboardPlugin.Actions;
using YMMKeyboardPlugin.Models;
using YMMKeyboardPlugin.Services;

namespace YMMKeyboardPlugin.Views;

public sealed class ActionTestWizardWindow : Window
{
    private readonly ObservableCollection<ActionTestScenario> scenarioItems = new();
    private readonly Dictionary<string, ActionTestResultEntry> resultEntriesByScenarioId = new(StringComparer.OrdinalIgnoreCase);
    private readonly ActionTestRun run;
    private ListBox scenarioListBox = null!;
    private TextBlock progressTextBlock = null!;
    private TextBlock actionIdTextBlock = null!;
    private TextBlock displayNameTextBlock = null!;
    private TextBlock categoryTextBlock = null!;
    private TextBlock implementationKindTextBlock = null!;
    private TextBlock commandStatusTextBlock = null!;
    private TextBlock preparationTextBlock = null!;
    private TextBlock executionTextBlock = null!;
    private TextBlock expectedTextBlock = null!;
    private TextBlock notesTextBlock = null!;
    private TextBlock executionStateTextBlock = null!;
    private TextBlock statusMessageTextBlock = null!;
    private TextBox memoTextBox = null!;
    private TextBlock saveStatusTextBlock = null!;

    private bool isUpdatingSelection;
    private int currentIndex;
    private ActionTestScenario? currentScenario;
    private ActionExecutionResult? lastExecutionResult;

    public ActionTestWizardWindow()
    {
        Title = "総合動作検証ウィザード";
        Width = 1320;
        Height = 860;
        MinWidth = 1100;
        MinHeight = 760;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        run = ActionTestResultStore.CreateRun();
        LoadLatestResults();

        foreach (var scenario in ActionTestScenarioFactory.CreateScenarios())
            scenarioItems.Add(scenario);

        var root = new Grid
        {
            Margin = new Thickness(12),
        };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        root.Children.Add(BuildHeader());
        var mainGrid = BuildMainGrid();
        Grid.SetRow(mainGrid, 1);
        root.Children.Add(mainGrid);
        var footer = BuildFooter();
        Grid.SetRow(footer, 2);
        root.Children.Add(footer);

        Content = root;

        scenarioListBox.ItemsSource = scenarioItems;
        scenarioListBox.SelectedIndex = scenarioItems.Count > 0 ? 0 : -1;
        if (scenarioListBox.SelectedIndex >= 0)
            UpdateSelection();
    }

    private UIElement BuildHeader()
    {
        var border = CreateCardBorder();
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var left = new StackPanel();
        left.Children.Add(new TextBlock
        {
            Text = "総合動作検証ウィザード",
            FontSize = 20,
            FontWeight = FontWeights.Bold,
        });
        left.Children.Add(new TextBlock
        {
            Margin = new Thickness(0, 6, 0, 0),
            Text = "ActionCatalog の実装順ではなく、実機確認しやすい順に並べて順番に検証します。各項目は通常の Action 実行経路で動かします。",
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.DimGray,
        });

        var right = new Border
        {
            Padding = new Thickness(12),
            Background = Brushes.White,
            BorderBrush = Brushes.LightGray,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
        };
        var statusStack = new StackPanel();
        statusStack.Children.Add(new TextBlock
        {
            Text = "進捗",
            FontWeight = FontWeights.Bold,
        });
        progressTextBlock = new TextBlock
        {
            Margin = new Thickness(0, 6, 0, 0),
            FontSize = 18,
            FontWeight = FontWeights.SemiBold,
        };
        statusStack.Children.Add(progressTextBlock);
        saveStatusTextBlock = new TextBlock
        {
            Margin = new Thickness(0, 6, 0, 0),
            Foreground = Brushes.DimGray,
            TextWrapping = TextWrapping.Wrap,
        };
        statusStack.Children.Add(saveStatusTextBlock);
        right.Child = statusStack;

        grid.Children.Add(left);
        Grid.SetColumn(right, 2);
        grid.Children.Add(right);
        border.Child = grid;
        return border;
    }

    private UIElement BuildMainGrid()
    {
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.15, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2.1, GridUnitType.Star) });

        var listBorder = CreateCardBorder();
        var listGrid = new Grid();
        listGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        listGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        var listHeader = new StackPanel();
        listHeader.Children.Add(new TextBlock
        {
            Text = "シナリオ一覧",
            FontWeight = FontWeights.Bold,
        });
        listHeader.Children.Add(new TextBlock
        {
            Margin = new Thickness(0, 4, 0, 0),
            Text = "上から順番に進めます。ItemParameter は ParameterName ごとの複数シナリオです。",
            Foreground = Brushes.DimGray,
            TextWrapping = TextWrapping.Wrap,
        });
        listGrid.Children.Add(listHeader);

        scenarioListBox = new ListBox
        {
            Margin = new Thickness(0, 10, 0, 0),
            DisplayMemberPath = nameof(ActionTestScenario.DisplayName),
            BorderThickness = new Thickness(1),
            BorderBrush = Brushes.LightGray,
        };
        scenarioListBox.SelectionChanged += ScenarioListBox_OnSelectionChanged;
        Grid.SetRow(scenarioListBox, 1);
        listGrid.Children.Add(scenarioListBox);
        listBorder.Child = listGrid;

        var detailBorder = CreateCardBorder();
        var detailScroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        };
        var detailStack = new StackPanel();
        detailStack.Children.Add(CreateDetailHeader());
        detailStack.Children.Add(CreateDetailBlock("ActionId", out actionIdTextBlock));
        detailStack.Children.Add(CreateDetailBlock("表示名", out displayNameTextBlock));
        detailStack.Children.Add(CreateDetailBlock("Category", out categoryTextBlock));
        detailStack.Children.Add(CreateDetailBlock("ImplementationKind", out implementationKindTextBlock));
        detailStack.Children.Add(CreateDetailBlock("CommandStatus", out commandStatusTextBlock));
        detailStack.Children.Add(CreateDetailBlock("事前準備", out preparationTextBlock));
        detailStack.Children.Add(CreateDetailBlock("実行内容", out executionTextBlock));
        detailStack.Children.Add(CreateDetailBlock("期待結果", out expectedTextBlock));
        detailStack.Children.Add(CreateDetailBlock("注意点", out notesTextBlock));
        detailStack.Children.Add(CreateDetailBlock("実行結果", out executionStateTextBlock));
        detailStack.Children.Add(CreateDetailBlock("メッセージ", out statusMessageTextBlock));
        detailStack.Children.Add(CreateMemoBlock());
        detailScroll.Content = detailStack;
        detailBorder.Child = detailScroll;

        grid.Children.Add(listBorder);
        Grid.SetColumn(detailBorder, 2);
        grid.Children.Add(detailBorder);
        return grid;
    }

    private UIElement BuildFooter()
    {
        var border = CreateCardBorder();
        var panel = new StackPanel();
        panel.Children.Add(new TextBlock
        {
            Text = "操作",
            FontWeight = FontWeights.Bold,
        });

        var row1 = new WrapPanel
        {
            Margin = new Thickness(0, 8, 0, 0),
            ItemHeight = 32,
            ItemWidth = 128,
        };
        row1.Children.Add(CreateButton("テスト開始", StartCurrentScenario));
        row1.Children.Add(CreateButton("成功", () => CompleteCurrentScenario(ActionTestResultOutcome.Success)));
        row1.Children.Add(CreateButton("失敗", () => CompleteCurrentScenario(ActionTestResultOutcome.Failure)));
        row1.Children.Add(CreateButton("スキップ", () => CompleteCurrentScenario(ActionTestResultOutcome.Skipped)));
        row1.Children.Add(CreateButton("未確認", () => CompleteCurrentScenario(ActionTestResultOutcome.Unconfirmed)));
        row1.Children.Add(CreateButton("前へ", GoPreviousScenario));
        row1.Children.Add(CreateButton("次へ", GoNextScenario));
        row1.Children.Add(CreateButton("結果保存", SaveResults));
        row1.Children.Add(CreateButton("中断", CloseWithSave));
        panel.Children.Add(row1);

        border.Child = panel;
        return border;
    }

    private static Border CreateCardBorder()
    {
        return new Border
        {
            Padding = new Thickness(12),
            Background = Brushes.WhiteSmoke,
            BorderBrush = Brushes.LightGray,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
        };
    }

    private static UIElement CreateDetailHeader()
    {
        return new StackPanel
        {
            Children =
            {
                new TextBlock
                {
                    Text = "選択中のシナリオ",
                    FontWeight = FontWeights.Bold,
                },
                new TextBlock
                {
                    Margin = new Thickness(0, 4, 0, 0),
                    Foreground = Brushes.DimGray,
                    TextWrapping = TextWrapping.Wrap,
                    Text = "テスト開始を押したら、通常の Action 実行経路で処理されます。結果を記録して次へ進めます。",
                },
            },
        };
    }

    private Border CreateMemoBlock()
    {
        var border = new Border
        {
            Margin = new Thickness(0, 10, 0, 0),
            Padding = new Thickness(12),
            Background = Brushes.White,
            BorderBrush = Brushes.LightGray,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
        };

        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = "メモ",
            FontWeight = FontWeights.Bold,
        });

        memoTextBox = new TextBox
        {
            Margin = new Thickness(0, 6, 0, 0),
            AcceptsReturn = true,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            TextWrapping = TextWrapping.Wrap,
            MinHeight = 120,
        };
        memoTextBox.TextChanged += MemoTextBox_OnTextChanged;
        stack.Children.Add(memoTextBox);
        border.Child = stack;
        return border;
    }

    private static Border CreateDetailBlock(string title, out TextBlock valueTextBlock)
    {
        var border = new Border
        {
            Margin = new Thickness(0, 10, 0, 0),
            Padding = new Thickness(12),
            Background = Brushes.White,
            BorderBrush = Brushes.LightGray,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
        };

        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = title,
            FontWeight = FontWeights.Bold,
        });

        valueTextBlock = new TextBlock
        {
            Margin = new Thickness(0, 6, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            Foreground = Brushes.DimGray,
        };
        stack.Children.Add(valueTextBlock);
        border.Child = stack;
        return border;
    }

    private static Button CreateButton(string text, Action action)
    {
        var button = new Button
        {
            Content = text,
            MinWidth = 104,
            Margin = new Thickness(0, 0, 8, 8),
            Padding = new Thickness(10, 4, 10, 4),
        };
        button.Click += (_, _) => action();
        return button;
    }

    private void ScenarioListBox_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (isUpdatingSelection)
            return;

        UpdateSelection();
    }

    private void UpdateSelection()
    {
        var selectedScenario = scenarioListBox.SelectedItem as ActionTestScenario;
        if (selectedScenario is null)
            return;

        SaveCurrentMemo();
        currentIndex = scenarioItems.IndexOf(selectedScenario);
        currentScenario = selectedScenario;

        isUpdatingSelection = true;
        try
        {
            progressTextBlock.Text = $"{currentIndex + 1} / {scenarioItems.Count}";
            actionIdTextBlock.Text = selectedScenario.ActionId;
            displayNameTextBlock.Text = selectedScenario.DisplayName;
            categoryTextBlock.Text = selectedScenario.Category;
            implementationKindTextBlock.Text = selectedScenario.ImplementationKind.ToString();
            commandStatusTextBlock.Text = selectedScenario.CommandStatus;
            preparationTextBlock.Text = selectedScenario.PreparationText;
            executionTextBlock.Text = selectedScenario.ExecutionText;
            expectedTextBlock.Text = selectedScenario.ExpectedResultText;
            notesTextBlock.Text = string.IsNullOrWhiteSpace(selectedScenario.NotesText) ? "なし" : selectedScenario.NotesText;

            if (resultEntriesByScenarioId.TryGetValue(selectedScenario.ScenarioId, out var resultEntry))
            {
                executionStateTextBlock.Text = string.IsNullOrWhiteSpace(resultEntry.ExecutionStatus)
                    ? "未実行"
                    : $"{resultEntry.ExecutionStatus} / {resultEntry.Result}";
                statusMessageTextBlock.Text = string.IsNullOrWhiteSpace(resultEntry.ExecutionMessage)
                    ? "前回の実行結果があります。"
                    : resultEntry.ExecutionMessage;
                memoTextBox.Text = resultEntry.UserMemo;
            }
            else
            {
                executionStateTextBlock.Text = "未実行";
                statusMessageTextBlock.Text = "テスト開始を押すと実行されます。";
                memoTextBox.Text = string.Empty;
            }
        }
        finally
        {
            isUpdatingSelection = false;
        }
    }

    private void MemoTextBox_OnTextChanged(object sender, TextChangedEventArgs e)
    {
        if (isUpdatingSelection)
            return;

        SaveCurrentMemo();
    }

    private void SaveCurrentMemo()
    {
        if (currentScenario is null)
            return;

        var entry = EnsureEntry(currentScenario);
        entry.UserMemo = memoTextBox.Text;
    }

    private ActionTestResultEntry EnsureEntry(ActionTestScenario scenario)
    {
        if (!resultEntriesByScenarioId.TryGetValue(scenario.ScenarioId, out var entry))
        {
            entry = CreateEntry(scenario);
            resultEntriesByScenarioId[scenario.ScenarioId] = entry;
        }

        return entry;
    }

    private ActionTestResultEntry CreateEntry(ActionTestScenario scenario)
    {
        return new ActionTestResultEntry
        {
            ScenarioId = scenario.ScenarioId,
            ActionId = scenario.ActionId,
            DisplayName = scenario.DisplayName,
            Category = scenario.Category,
            ImplementationKind = scenario.ImplementationKind.ToString(),
            CommandStatus = scenario.CommandStatus,
            StartedAt = DateTimeOffset.Now,
            ParametersJson = JsonSerializer.Serialize(scenario.Parameters),
            UserMemo = memoTextBox.Text,
        };
    }

    private void StartCurrentScenario()
    {
        if (currentScenario is null)
            return;

        var entry = CreateEntry(currentScenario);
        resultEntriesByScenarioId[currentScenario.ScenarioId] = entry;
        lastExecutionResult = ExecuteScenario(currentScenario);

        entry.ExecutionStatus = lastExecutionResult.Status.ToString();
        entry.ExecutionMessage = lastExecutionResult.Message;
        entry.FinishedAt = DateTimeOffset.Now;
        entry.ElapsedSeconds = Math.Max(0, (entry.FinishedAt - entry.StartedAt).TotalSeconds);
        entry.UserMemo = memoTextBox.Text;
        executionStateTextBlock.Text = $"{entry.ExecutionStatus} / {entry.Result}";
        statusMessageTextBlock.Text = string.IsNullOrWhiteSpace(entry.ExecutionMessage)
            ? "実行しました。"
            : entry.ExecutionMessage;
        RefreshSaveStatus("テストを実行しました。");
    }

    private ActionExecutionResult ExecuteScenario(ActionTestScenario scenario)
    {
        try
        {
            var config = new YMMKeyboardPlugin.Settings.ButtonConfig
            {
                ActionId = scenario.ActionId,
                ActionCategory = scenario.Category,
                ActionName = scenario.DisplayName,
                Parameter = BuildParameterString(scenario.Parameters),
            };

            var switchName = scenario.ScenarioId;
            return ActionExecutorRegistry.Execute(config, switchName, "ActionTestWizard");
        }
        catch (Exception ex)
        {
            return ActionExecutionResult.Failed(ex.Message, ex, scenario.ImplementationKind);
        }
    }

    private static string BuildParameterString(IReadOnlyDictionary<string, string> parameters)
    {
        if (parameters.Count == 0)
            return string.Empty;

        return string.Join(";", parameters.Select(pair => $"{pair.Key}={pair.Value}"));
    }

    private void CompleteCurrentScenario(ActionTestResultOutcome outcome)
    {
        if (currentScenario is null)
            return;

        var entry = EnsureEntry(currentScenario);
        entry.UserMemo = memoTextBox.Text;
        entry.Result = outcome.ToString();
        entry.FinishedAt = DateTimeOffset.Now;
        entry.ElapsedSeconds = Math.Max(0, (entry.FinishedAt - entry.StartedAt).TotalSeconds);

        if (lastExecutionResult is not null && string.IsNullOrWhiteSpace(entry.ExecutionStatus))
        {
            entry.ExecutionStatus = lastExecutionResult.Status.ToString();
            entry.ExecutionMessage = lastExecutionResult.Message;
        }

        executionStateTextBlock.Text = $"{entry.ExecutionStatus} / {entry.Result}";
        statusMessageTextBlock.Text = string.IsNullOrWhiteSpace(entry.ExecutionMessage)
            ? "結果を記録しました。"
            : entry.ExecutionMessage;

        SaveResults();
        GoNextScenario();
    }

    private void GoPreviousScenario()
    {
        if (scenarioItems.Count == 0)
            return;

        var nextIndex = Math.Max(0, currentIndex - 1);
        scenarioListBox.SelectedIndex = nextIndex;
        scenarioListBox.ScrollIntoView(scenarioListBox.SelectedItem);
    }

    private void GoNextScenario()
    {
        if (scenarioItems.Count == 0)
            return;

        var nextIndex = Math.Min(scenarioItems.Count - 1, currentIndex + 1);
        scenarioListBox.SelectedIndex = nextIndex;
        scenarioListBox.ScrollIntoView(scenarioListBox.SelectedItem);
    }

    private void SaveResults()
    {
        SaveCurrentMemo();
        run.Results.Clear();

        foreach (var scenario in scenarioItems)
        {
            if (resultEntriesByScenarioId.TryGetValue(scenario.ScenarioId, out var entry))
                run.Results.Add(entry);
        }

        var path = ActionTestResultStore.Save(run);
        RefreshSaveStatus($"保存しました: {path}");
    }

    private void CloseWithSave()
    {
        SaveResults();
        Close();
    }

    private void RefreshSaveStatus(string message)
    {
        saveStatusTextBlock.Text = message;
    }

    private void LoadLatestResults()
    {
        var latest = ActionTestResultStore.LoadLatest();
        if (latest is null)
            return;

        foreach (var entry in latest.Results)
        {
            if (string.IsNullOrWhiteSpace(entry.ScenarioId))
                continue;

            resultEntriesByScenarioId[entry.ScenarioId] = entry;
        }
    }
}
