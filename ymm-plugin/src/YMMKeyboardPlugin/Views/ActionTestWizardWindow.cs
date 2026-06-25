using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using YMMKeyboardPlugin.Actions;
using YMMKeyboardPlugin.Models;
using YMMKeyboardPlugin.Services;

namespace YMMKeyboardPlugin.Views;

public sealed partial class ActionTestWizardWindow : Window
{
    private readonly List<ActionTestScenario> allScenarioItems = new();
    private readonly ObservableCollection<ActionTestScenario> scenarioItems = new();
    private readonly Dictionary<string, ActionTestResultEntry> resultEntriesByScenarioId = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> historicalSucceededScenarioIds = new(StringComparer.OrdinalIgnoreCase);
    private readonly ActionTestRun run;

    private ListBox scenarioListBox = null!;
    private TextBlock progressTextBlock = null!;
    private TextBlock summaryTextBlock = null!;
    private TextBlock countTextBlock = null!;
    private TextBlock modeTextBlock = null!;
    private ProgressBar progressBar = null!;
    private TextBlock saveStatusTextBlock = null!;

    private TextBlock scenarioTitleTextBlock = null!;
    private TextBlock scenarioMetaTextBlock = null!;
    private TextBlock scenarioIdValueTextBlock = null!;
    private TextBlock actionIdValueTextBlock = null!;
    private TextBlock categoryValueTextBlock = null!;
    private TextBlock implementationKindValueTextBlock = null!;
    private TextBlock commandStatusValueTextBlock = null!;
    private TextBlock parameterNameValueTextBlock = null!;
    private TextBlock operationValueTextBlock = null!;
    private TextBlock valueValueTextBlock = null!;
    private TextBlock parameterSummaryValueTextBlock = null!;
    private TextBlock preparationValueTextBlock = null!;
    private TextBlock executionValueTextBlock = null!;
    private TextBlock expectedValueTextBlock = null!;
    private TextBlock notesValueTextBlock = null!;
    private TextBlock executionStatusValueTextBlock = null!;
    private TextBlock executionMessageValueTextBlock = null!;
    private TextBox memoTextBox = null!;
    private TextBlock memoPlaceholderTextBlock = null!;

    private Button startButton = null!;
    private Button successButton = null!;
    private Button failureButton = null!;
    private Button skippedButton = null!;
    private Button unconfirmedButton = null!;
    private Button previousButton = null!;
    private Button nextButton = null!;
    private Button saveButton = null!;
    private Button interruptButton = null!;
    private Button unsuccessfulOnlyButton = null!;
    private Button allButton = null!;
    private Button successfulOnlyButton = null!;
    private Button resetSuccessExclusionButton = null!;

    private bool isUpdatingUi;
    private bool isExecuting;
    private bool isDirty;
    private bool successExclusionEnabled = true;
    private ActionTestScenarioDisplayMode displayMode = ActionTestScenarioDisplayMode.UnsuccessfulOnly;
    private int currentIndex;
    private ActionTestScenario? currentScenario;
    private ActionTestResultEntry? currentEntry;

    public ActionTestWizardWindow()
    {
        Title = "総合動作検証ウィザード";
        Width = 1280;
        Height = 880;
        MinWidth = 1080;
        MinHeight = 760;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        run = ActionTestResultStore.CreateRun();
        var latestResults = ActionTestResultStore.LoadLatest();
        var historicalRuns = ActionTestResultStore.LoadAll();
        LoadLatestResults(latestResults);

        historicalSucceededScenarioIds.UnionWith(ActionTestScenarioFactory.GetSuccessfulScenarioIds(historicalRuns));
        run.ExcludedSucceededScenarioIds.Clear();
        run.ExcludedSucceededScenarioIds.AddRange(historicalSucceededScenarioIds.OrderBy(id => id, StringComparer.OrdinalIgnoreCase));

        allScenarioItems.AddRange(ActionTestScenarioFactory.CreateScenarios());

        Content = BuildRoot();

        scenarioListBox.ItemsSource = scenarioItems;
        ApplyScenarioFilter(selectCurrentScenario: false);
    }

    private UIElement BuildRoot()
    {
        var root = new Grid
        {
            Margin = new Thickness(10),
        };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(10) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(10) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        var header = BuildHeaderCard();
        Grid.SetRow(header, 0);
        root.Children.Add(header);

        var main = BuildMainCard();
        Grid.SetRow(main, 2);
        root.Children.Add(main);

        var footer = BuildFooterCard();
        Grid.SetRow(footer, 4);
        root.Children.Add(footer);

        return root;
    }

    private Border BuildHeaderCard()
    {
        var border = CreateCardBorder();

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(2.15, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.05, GridUnitType.Star) });

        var left = new StackPanel();
        left.Children.Add(new TextBlock
        {
            Text = "総合動作検証ウィザード",
            FontSize = 16,
            FontWeight = FontWeights.Bold,
        });
        left.Children.Add(new TextBlock
        {
            Margin = new Thickness(0, 6, 0, 0),
            Foreground = MutedTextBrush,
            TextWrapping = TextWrapping.Wrap,
            Text = "ActionCatalog の登録順ではなく、実機で確認しやすい順に並べたシナリオを順番に確認します。各 Action は通常の実行経路で動かします。",
        });
        left.Children.Add(new TextBlock
        {
            Margin = new Thickness(0, 4, 0, 0),
            Foreground = MutedTextBrush,
            TextWrapping = TextWrapping.Wrap,
            Text = "結果とメモは保存対象です。保存すると JSON と Markdown の両方が出力されます。",
        });

        var right = new Border
        {
            Padding = new Thickness(10),
            Background = Brushes.White,
            BorderBrush = CardBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
        };

        var status = new StackPanel();
        status.Children.Add(new TextBlock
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
        status.Children.Add(progressTextBlock);

        progressBar = new ProgressBar
        {
            Margin = new Thickness(0, 8, 0, 0),
            Height = 8,
            Minimum = 0,
        };
        status.Children.Add(progressBar);

        summaryTextBlock = new TextBlock
        {
            Margin = new Thickness(0, 8, 0, 0),
            Foreground = MutedTextBrush,
            TextWrapping = TextWrapping.Wrap,
        };
        status.Children.Add(summaryTextBlock);

        saveStatusTextBlock = new TextBlock
        {
            Margin = new Thickness(0, 8, 0, 0),
            Foreground = MutedTextBrush,
            TextWrapping = TextWrapping.Wrap,
        };
        status.Children.Add(saveStatusTextBlock);

        countTextBlock = new TextBlock
        {
            Margin = new Thickness(0, 10, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            FontWeight = FontWeights.SemiBold,
        };
        status.Children.Add(countTextBlock);

        modeTextBlock = new TextBlock
        {
            Margin = new Thickness(0, 4, 0, 0),
            Foreground = MutedTextBrush,
            TextWrapping = TextWrapping.Wrap,
        };
        status.Children.Add(modeTextBlock);

        var modeButtons = new UniformGrid
        {
            Margin = new Thickness(0, 8, 0, 0),
            Columns = 4,
        };
        unsuccessfulOnlyButton = CreateButton("未成功のみ", (_, _) => SetDisplayMode(ActionTestScenarioDisplayMode.UnsuccessfulOnly));
        allButton = CreateButton("全件", (_, _) => SetDisplayMode(ActionTestScenarioDisplayMode.All));
        successfulOnlyButton = CreateButton("成功済みのみ", (_, _) => SetDisplayMode(ActionTestScenarioDisplayMode.SuccessfulOnly));
        resetSuccessExclusionButton = CreateButton("成功済み除外をリセット", ResetSuccessExclusionButton_OnClick);
        modeButtons.Children.Add(unsuccessfulOnlyButton);
        modeButtons.Children.Add(allButton);
        modeButtons.Children.Add(successfulOnlyButton);
        modeButtons.Children.Add(resetSuccessExclusionButton);
        status.Children.Add(modeButtons);

        right.Child = status;
        Grid.SetColumn(left, 0);
        Grid.SetColumn(right, 2);
        grid.Children.Add(left);
        grid.Children.Add(right);

        border.Child = grid;
        return border;
    }

    private Border BuildMainCard()
    {
        var border = CreateCardBorder();

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.08, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.92, GridUnitType.Star) });

        var listCard = BuildScenarioListCard();
        Grid.SetColumn(listCard, 0);
        grid.Children.Add(listCard);

        var detailCard = BuildDetailCard();
        Grid.SetColumn(detailCard, 2);
        grid.Children.Add(detailCard);

        border.Child = grid;
        return border;
    }

    private Border BuildScenarioListCard()
    {
        var border = CreateCardBorder();

        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = "シナリオ一覧",
            FontSize = 14,
            FontWeight = FontWeights.Bold,
        });
        stack.Children.Add(new TextBlock
        {
            Margin = new Thickness(0, 4, 0, 0),
            Foreground = MutedTextBrush,
            TextWrapping = TextWrapping.Wrap,
            Text = "上から順番に進めます。項目を選ぶと右側に準備手順と詳細が表示されます。",
        });

        scenarioListBox = new ListBox
        {
            Margin = new Thickness(0, 10, 0, 0),
            BorderBrush = CardBorderBrush,
            BorderThickness = new Thickness(1),
            Background = Brushes.White,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
        };
        scenarioListBox.ItemTemplate = BuildScenarioItemTemplate();
        scenarioListBox.SelectionChanged += ScenarioListBox_OnSelectionChanged;
        stack.Children.Add(scenarioListBox);

        border.Child = stack;
        return border;
    }

    private static DataTemplate BuildScenarioItemTemplate()
    {
        var template = new DataTemplate(typeof(ActionTestScenario));

        var root = new FrameworkElementFactory(typeof(StackPanel));
        root.SetValue(StackPanel.MarginProperty, new Thickness(0, 4, 0, 4));

        var name = new FrameworkElementFactory(typeof(TextBlock));
        name.SetBinding(TextBlock.TextProperty, new Binding(nameof(ActionTestScenario.DisplayName)));
        name.SetValue(TextBlock.FontWeightProperty, FontWeights.SemiBold);
        root.AppendChild(name);

        var meta = new FrameworkElementFactory(typeof(TextBlock));
        meta.SetBinding(TextBlock.TextProperty, new Binding(nameof(ActionTestScenario.ScenarioId)));
        meta.SetValue(TextBlock.MarginProperty, new Thickness(0, 2, 0, 0));
        meta.SetValue(TextBlock.FontSizeProperty, 10.0);
        meta.SetValue(TextBlock.ForegroundProperty, MutedTextBrush);
        meta.SetValue(TextBlock.TextTrimmingProperty, TextTrimming.CharacterEllipsis);
        root.AppendChild(meta);

        template.VisualTree = root;
        return template;
    }

    private Border BuildDetailCard()
    {
        var border = CreateCardBorder();
        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
        };

        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = "現在のテスト内容",
            FontSize = 14,
            FontWeight = FontWeights.Bold,
        });
        stack.Children.Add(new TextBlock
        {
            Margin = new Thickness(0, 4, 0, 0),
            Foreground = MutedTextBrush,
            TextWrapping = TextWrapping.Wrap,
            Text = "通常の Action 実行経路で処理されます。結果とメモは保存対象です。",
        });

        scenarioTitleTextBlock = new TextBlock
        {
            Margin = new Thickness(0, 12, 0, 0),
            FontSize = 18,
            FontWeight = FontWeights.Bold,
        };
        stack.Children.Add(scenarioTitleTextBlock);

        scenarioMetaTextBlock = new TextBlock
        {
            Margin = new Thickness(0, 4, 0, 0),
            Foreground = MutedTextBrush,
            TextWrapping = TextWrapping.Wrap,
        };
        stack.Children.Add(scenarioMetaTextBlock);

        var infoGrid = new Grid
        {
            Margin = new Thickness(0, 12, 0, 0),
        };
        infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
        infoGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        infoGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        infoGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        infoGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        infoGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        AddInfoCell(infoGrid, 0, 0, "ScenarioId", out scenarioIdValueTextBlock);
        AddInfoCell(infoGrid, 0, 2, "ActionId", out actionIdValueTextBlock);
        AddInfoCell(infoGrid, 1, 0, "Category", out categoryValueTextBlock);
        AddInfoCell(infoGrid, 1, 2, "ImplementationKind", out implementationKindValueTextBlock);
        AddInfoCell(infoGrid, 2, 0, "CommandStatus", out commandStatusValueTextBlock);
        AddInfoCell(infoGrid, 2, 2, "ParameterName", out parameterNameValueTextBlock);
        AddInfoCell(infoGrid, 3, 0, "Operation", out operationValueTextBlock);
        AddInfoCell(infoGrid, 3, 2, "Value", out valueValueTextBlock);

        stack.Children.Add(infoGrid);

        var parameterBorder = CreateSubSectionBorder();
        parameterBorder.Margin = new Thickness(0, 12, 0, 0);
        parameterBorder.Child = CreateLabeledValue("Parameters", out parameterSummaryValueTextBlock);
        stack.Children.Add(parameterBorder);

        stack.Children.Add(CreateSectionBorder("事前準備", out preparationValueTextBlock, 12));
        stack.Children.Add(CreateSectionBorder("実行内容", out executionValueTextBlock, 12));
        stack.Children.Add(CreateSectionBorder("期待結果", out expectedValueTextBlock, 12));
        stack.Children.Add(CreateSectionBorder("注意点", out notesValueTextBlock, 12));

        var executionBorder = CreateSubSectionBorder();
        executionBorder.Margin = new Thickness(0, 12, 0, 0);
        var executionStack = new StackPanel();
        executionStack.Children.Add(new TextBlock
        {
            Text = "実行結果",
            FontWeight = FontWeights.Bold,
        });
        executionStatusValueTextBlock = new TextBlock
        {
            Margin = new Thickness(0, 6, 0, 0),
            TextWrapping = TextWrapping.Wrap,
        };
        executionStack.Children.Add(executionStatusValueTextBlock);
        executionMessageValueTextBlock = new TextBlock
        {
            Margin = new Thickness(0, 4, 0, 0),
            Foreground = MutedTextBrush,
            TextWrapping = TextWrapping.Wrap,
        };
        executionStack.Children.Add(executionMessageValueTextBlock);
        executionBorder.Child = executionStack;
        stack.Children.Add(executionBorder);

        scroll.Content = stack;
        border.Child = scroll;
        return border;
    }

    private Border BuildFooterCard()
    {
        var border = CreateCardBorder();
        var stack = new StackPanel();

        stack.Children.Add(new TextBlock
        {
            Text = "メモ",
            FontSize = 14,
            FontWeight = FontWeights.Bold,
        });
        stack.Children.Add(new TextBlock
        {
            Margin = new Thickness(0, 4, 0, 0),
            Foreground = MutedTextBrush,
            TextWrapping = TextWrapping.Wrap,
            Text = "メモは保存対象です。例: 反応なし / TextItem では成功 / 1回目だけ遅い / YMM4 非前面では失敗",
        });

        var memoGrid = new Grid
        {
            Margin = new Thickness(0, 8, 0, 0),
        };
        memoTextBox = new TextBox
        {
            AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            MinHeight = 120,
            BorderBrush = CardBorderBrush,
            BorderThickness = new Thickness(1),
            Padding = new Thickness(6),
            Background = Brushes.White,
        };
        memoTextBox.TextChanged += MemoTextBox_OnTextChanged;
        memoGrid.Children.Add(memoTextBox);

        memoPlaceholderTextBlock = new TextBlock
        {
            Margin = new Thickness(10, 8, 10, 8),
            Foreground = MutedTextBrush,
            IsHitTestVisible = false,
            TextWrapping = TextWrapping.Wrap,
            Text = "例: 反応なし / TextItem では成功 / YMM4 非前面では失敗 / 1回目だけ遅い",
        };
        memoGrid.Children.Add(memoPlaceholderTextBlock);

        stack.Children.Add(memoGrid);

        var startRow = new StackPanel
        {
            Margin = new Thickness(0, 10, 0, 0),
        };
        startButton = CreateButton("テスト開始", StartButton_OnClick);
        startButton.MinWidth = 140;
        startRow.Children.Add(startButton);
        stack.Children.Add(startRow);

        var resultButtons = new UniformGrid
        {
            Margin = new Thickness(0, 8, 0, 0),
            Columns = 4,
        };
        successButton = CreateButton("成功", SuccessButton_OnClick);
        failureButton = CreateButton("失敗", FailureButton_OnClick);
        skippedButton = CreateButton("スキップ", SkippedButton_OnClick);
        unconfirmedButton = CreateButton("未確認", UnconfirmedButton_OnClick);
        resultButtons.Children.Add(successButton);
        resultButtons.Children.Add(failureButton);
        resultButtons.Children.Add(skippedButton);
        resultButtons.Children.Add(unconfirmedButton);
        stack.Children.Add(resultButtons);

        var actionButtons = new UniformGrid
        {
            Margin = new Thickness(0, 8, 0, 0),
            Columns = 4,
        };
        previousButton = CreateButton("前へ", PreviousButton_OnClick);
        nextButton = CreateButton("次へ", NextButton_OnClick);
        saveButton = CreateButton("結果を保存", SaveButton_OnClick);
        interruptButton = CreateButton("中断", InterruptButton_OnClick);
        actionButtons.Children.Add(previousButton);
        actionButtons.Children.Add(nextButton);
        actionButtons.Children.Add(saveButton);
        actionButtons.Children.Add(interruptButton);
        stack.Children.Add(actionButtons);

        saveStatusTextBlock = new TextBlock
        {
            Margin = new Thickness(0, 6, 0, 0),
            Foreground = MutedTextBrush,
            TextWrapping = TextWrapping.Wrap,
        };
        stack.Children.Add(saveStatusTextBlock);

        stack.Children.Add(new TextBlock
        {
            Margin = new Thickness(0, 8, 0, 0),
            Foreground = MutedTextBrush,
            TextWrapping = TextWrapping.Wrap,
            Text = "結果未入力のまま移動する場合は確認します。保存すると JSON と Markdown の両方が出力されます。",
        });

        border.Child = stack;
        return border;
    }

    private static Border CreateCardBorder()
    {
        return new Border
        {
            Padding = new Thickness(10),
            Background = Brushes.White,
            BorderBrush = CardBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
        };
    }

    private static Border CreateSubSectionBorder()
    {
        return new Border
        {
            Padding = new Thickness(10),
            Background = Brushes.WhiteSmoke,
            BorderBrush = CardBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
        };
    }

    private static Border CreateLabeledValue(string label, out TextBlock valueTextBlock)
    {
        var border = new Border
        {
            Padding = new Thickness(10),
            Background = Brushes.White,
            BorderBrush = CardBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
        };

        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = label,
            FontWeight = FontWeights.Bold,
        });

        valueTextBlock = new TextBlock
        {
            Margin = new Thickness(0, 6, 0, 0),
            TextWrapping = TextWrapping.Wrap,
            Foreground = MutedTextBrush,
        };
        stack.Children.Add(valueTextBlock);

        border.Child = stack;
        return border;
    }

    private Border CreateSectionBorder(string title, out TextBlock valueTextBlock, double topMargin)
    {
        var border = CreateSubSectionBorder();
        border.Margin = new Thickness(0, topMargin, 0, 0);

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
        };
        stack.Children.Add(valueTextBlock);

        border.Child = stack;
        return border;
    }

    private void AddInfoCell(Grid grid, int row, int column, string label, out TextBlock valueTextBlock)
    {
        var border = new Border
        {
            Padding = new Thickness(10),
            Margin = new Thickness(0, 0, 0, 8),
            Background = Brushes.White,
            BorderBrush = CardBorderBrush,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
        };

        var stack = new StackPanel();
        stack.Children.Add(new TextBlock
        {
            Text = label,
            FontSize = 10,
            FontWeight = FontWeights.Bold,
            Foreground = MutedTextBrush,
        });

        valueTextBlock = new TextBlock
        {
            Margin = new Thickness(0, 4, 0, 0),
            TextWrapping = TextWrapping.Wrap,
        };
        stack.Children.Add(valueTextBlock);
        border.Child = stack;

        Grid.SetRow(border, row);
        Grid.SetColumn(border, column);
        grid.Children.Add(border);
    }

    private static Button CreateButton(string text, RoutedEventHandler handler)
    {
        var button = new Button
        {
            Content = text,
            Padding = new Thickness(10, 4, 10, 4),
            MinWidth = 92,
            Margin = new Thickness(0, 0, 8, 8),
            BorderThickness = new Thickness(1),
            BorderBrush = CardBorderBrush,
            Background = Brushes.White,
        };
        button.Click += handler;
        return button;
    }

    private void ScenarioListBox_OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (isUpdatingUi)
            return;

        UpdateSelection();
    }

    private void UpdateSelection()
    {
        if (scenarioListBox.SelectedItem is not ActionTestScenario selectedScenario)
            return;

        if (!PromptBeforeLeavingCurrentScenario())
        {
            isUpdatingUi = true;
            try
            {
                scenarioListBox.SelectedItem = currentScenario;
            }
            finally
            {
                isUpdatingUi = false;
            }
            return;
        }

        currentIndex = scenarioItems.IndexOf(selectedScenario);
        currentScenario = selectedScenario;
        currentEntry = GetOrCreateEntry(selectedScenario);

        isUpdatingUi = true;
        try
        {
            scenarioTitleTextBlock.Text = selectedScenario.DisplayName;
            scenarioMetaTextBlock.Text = $"{selectedScenario.Category} / {selectedScenario.ImplementationKind} / {selectedScenario.CommandStatus}";
            scenarioIdValueTextBlock.Text = selectedScenario.ScenarioId;
            actionIdValueTextBlock.Text = selectedScenario.ActionId;
            categoryValueTextBlock.Text = selectedScenario.Category;
            implementationKindValueTextBlock.Text = selectedScenario.ImplementationKind.ToString();
            commandStatusValueTextBlock.Text = selectedScenario.CommandStatus;
            parameterNameValueTextBlock.Text = GetParameterValue(selectedScenario, "ParameterName");
            operationValueTextBlock.Text = GetParameterValue(selectedScenario, "Operation");
            valueValueTextBlock.Text = GetParameterValue(selectedScenario, "Value");
            parameterSummaryValueTextBlock.Text = BuildParameterSummary(selectedScenario.Parameters);
            preparationValueTextBlock.Text = selectedScenario.PreparationText;
            executionValueTextBlock.Text = selectedScenario.ExecutionText;
            expectedValueTextBlock.Text = selectedScenario.ExpectedResultText;
            notesValueTextBlock.Text = string.IsNullOrWhiteSpace(selectedScenario.NotesText) ? "なし" : selectedScenario.NotesText;
            executionStatusValueTextBlock.Text = GetExecutionStatusText(currentEntry);
            executionMessageValueTextBlock.Text = GetExecutionMessageText(currentEntry);

            memoTextBox.TextChanged -= MemoTextBox_OnTextChanged;
            memoTextBox.Text = currentEntry?.UserMemo ?? string.Empty;
            memoTextBox.TextChanged += MemoTextBox_OnTextChanged;
            memoPlaceholderTextBlock.Visibility = string.IsNullOrWhiteSpace(memoTextBox.Text) ? Visibility.Visible : Visibility.Collapsed;
            saveStatusTextBlock.Text = isDirty ? "未保存の変更があります。" : "保存済みです。";
        }
        finally
        {
            isUpdatingUi = false;
        }

        UpdateSummary();
        UpdateButtons();
    }

    private void ApplyScenarioFilter(bool selectCurrentScenario = true)
    {
        if (scenarioItems.Count == 0 && allScenarioItems.Count == 0)
            return;

        if (selectCurrentScenario && !PromptBeforeLeavingCurrentScenario())
            return;

        var previousScenarioId = selectCurrentScenario ? currentScenario?.ScenarioId : null;

        var filteredScenarios = displayMode switch
        {
            ActionTestScenarioDisplayMode.All => allScenarioItems,
            ActionTestScenarioDisplayMode.SuccessfulOnly => allScenarioItems.Where(scenario => historicalSucceededScenarioIds.Contains(scenario.ScenarioId)).ToList(),
            _ => successExclusionEnabled
                ? allScenarioItems.Where(scenario => !historicalSucceededScenarioIds.Contains(scenario.ScenarioId)).ToList()
                : allScenarioItems.ToList(),
        };

        scenarioItems.Clear();
        foreach (var scenario in filteredScenarios)
            scenarioItems.Add(scenario);

        UpdateFilterStateTexts();
        UpdateCurrentRunExclusions();

        if (scenarioItems.Count == 0)
        {
            currentIndex = -1;
            currentScenario = null;
            currentEntry = null;
            isUpdatingUi = true;
            try
            {
                scenarioListBox.SelectedIndex = -1;
            }
            finally
            {
                isUpdatingUi = false;
            }

            UpdateSummary();
            UpdateButtons();
            return;
        }

        var targetScenario = !string.IsNullOrWhiteSpace(previousScenarioId)
            ? scenarioItems.FirstOrDefault(scenario => string.Equals(scenario.ScenarioId, previousScenarioId, StringComparison.OrdinalIgnoreCase))
            : scenarioItems[0];

        if (targetScenario is null)
            targetScenario = scenarioItems[0];

        currentScenario = null;
        currentEntry = null;
        isUpdatingUi = true;
        try
        {
            scenarioListBox.SelectedItem = targetScenario;
            scenarioListBox.ScrollIntoView(targetScenario);
        }
        finally
        {
            isUpdatingUi = false;
        }

        UpdateSelection();
    }

    private void SetDisplayMode(ActionTestScenarioDisplayMode mode)
    {
        if (displayMode == mode)
            return;

        displayMode = mode;
        ApplyScenarioFilter();
    }

    private void ResetSuccessExclusionButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (!successExclusionEnabled)
            return;

        successExclusionEnabled = false;
        ApplyScenarioFilter();
    }

    private void UpdateSummary()
    {
        if (scenarioItems.Count == 0)
        {
            progressTextBlock.Text = "0 / 0";
            progressBar.Maximum = 1;
            progressBar.Value = 0;
            summaryTextBlock.Text = "シナリオがありません。";
            return;
        }

        var completedCount = scenarioItems.Count(IsCompleted);
        progressTextBlock.Text = $"{Math.Min(currentIndex + 1, scenarioItems.Count)} / {scenarioItems.Count}";
        progressBar.Maximum = scenarioItems.Count;
        progressBar.Value = Math.Min(currentIndex + 1, scenarioItems.Count);

        var commandTotal = scenarioItems.Count(s => s.ImplementationKind == ActionImplementationKind.Command);
        var partialTotal = scenarioItems.Count(s => s.ImplementationKind == ActionImplementationKind.Partial);
        var shortcutTotal = scenarioItems.Count(s => s.ImplementationKind == ActionImplementationKind.Shortcut);
        var directApiTotal = scenarioItems.Count(s => s.ImplementationKind == ActionImplementationKind.DirectApi);

        var commandDone = scenarioItems.Count(s => s.ImplementationKind == ActionImplementationKind.Command && IsCompleted(s));
        var partialDone = scenarioItems.Count(s => s.ImplementationKind == ActionImplementationKind.Partial && IsCompleted(s));
        var shortcutDone = scenarioItems.Count(s => s.ImplementationKind == ActionImplementationKind.Shortcut && IsCompleted(s));
        var directApiDone = scenarioItems.Count(s => s.ImplementationKind == ActionImplementationKind.DirectApi && IsCompleted(s));

        var successCount = resultEntriesByScenarioId.Values.Count(entry => string.Equals(entry.Result, ActionTestResultOutcome.Success.ToString(), StringComparison.OrdinalIgnoreCase));
        var failureCount = resultEntriesByScenarioId.Values.Count(entry => string.Equals(entry.Result, ActionTestResultOutcome.Failure.ToString(), StringComparison.OrdinalIgnoreCase));
        var skippedCount = resultEntriesByScenarioId.Values.Count(entry => string.Equals(entry.Result, ActionTestResultOutcome.Skipped.ToString(), StringComparison.OrdinalIgnoreCase));
        var unconfirmedCount = resultEntriesByScenarioId.Values.Count(entry => string.Equals(entry.Result, ActionTestResultOutcome.Unconfirmed.ToString(), StringComparison.OrdinalIgnoreCase));

        summaryTextBlock.Text =
            $"{completedCount} / {scenarioItems.Count}\n" +
            $"Command: {commandDone} / {commandTotal}  Partial: {partialDone} / {partialTotal}\n" +
            $"Shortcut: {shortcutDone} / {shortcutTotal}  DirectApi: {directApiDone} / {directApiTotal}\n" +
            $"成功: {successCount}  失敗: {failureCount}  スキップ: {skippedCount}  未確認: {unconfirmedCount}";
    }

    private bool IsCompleted(ActionTestScenario scenario)
    {
        return resultEntriesByScenarioId.TryGetValue(scenario.ScenarioId, out var entry)
               && !string.IsNullOrWhiteSpace(entry.Result);
    }

    private static string GetParameterValue(ActionTestScenario scenario, string key)
    {
        return scenario.Parameters.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value)
            ? value
            : "なし";
    }

    private static string BuildParameterSummary(IReadOnlyDictionary<string, string> parameters)
    {
        if (parameters.Count == 0)
            return "なし";

        return string.Join(", ", parameters.Select(pair => $"{pair.Key}={pair.Value}"));
    }

    private static string GetExecutionStatusText(ActionTestResultEntry? entry)
    {
        if (entry is null || string.IsNullOrWhiteSpace(entry.ExecutionStatus))
            return "未実行";

        return entry.ExecutionStatus;
    }

    private static string GetExecutionMessageText(ActionTestResultEntry? entry)
    {
        if (entry is null || string.IsNullOrWhiteSpace(entry.ExecutionMessage))
            return "テスト開始で実行します。";

        return entry.ExecutionMessage;
    }

    private ActionTestResultEntry GetOrCreateEntry(ActionTestScenario scenario)
    {
        if (resultEntriesByScenarioId.TryGetValue(scenario.ScenarioId, out var existing))
            return existing;

        var entry = new ActionTestResultEntry
        {
            ScenarioId = scenario.ScenarioId,
            ActionId = scenario.ActionId,
            DisplayName = scenario.DisplayName,
            Category = scenario.Category,
            ImplementationKind = scenario.ImplementationKind.ToString(),
            CommandStatus = scenario.CommandStatus,
            ParametersJson = JsonSerializer.Serialize(scenario.Parameters),
            StartedAt = DateTimeOffset.Now,
        };
        resultEntriesByScenarioId[scenario.ScenarioId] = entry;
        return entry;
    }

    private void MemoTextBox_OnTextChanged(object sender, TextChangedEventArgs e)
    {
        if (isUpdatingUi)
            return;

        memoPlaceholderTextBlock.Visibility = string.IsNullOrWhiteSpace(memoTextBox.Text) ? Visibility.Visible : Visibility.Collapsed;

        if (currentEntry is null)
            return;

        currentEntry.UserMemo = memoTextBox.Text;
        isDirty = true;
        saveStatusTextBlock.Text = "未保存の変更があります。";
        UpdateButtons();
    }

    private void StartButton_OnClick(object sender, RoutedEventArgs e)
    {
        ExecuteCurrentScenario();
    }

    private void ExecuteCurrentScenario()
    {
        if (currentScenario is null || isExecuting)
            return;

        isExecuting = true;
        UpdateButtons();

        try
        {
            var startedAt = DateTimeOffset.Now;
            currentEntry = new ActionTestResultEntry
            {
                ScenarioId = currentScenario.ScenarioId,
                ActionId = currentScenario.ActionId,
                DisplayName = currentScenario.DisplayName,
                Category = currentScenario.Category,
                ImplementationKind = currentScenario.ImplementationKind.ToString(),
                CommandStatus = currentScenario.CommandStatus,
                ParametersJson = JsonSerializer.Serialize(currentScenario.Parameters),
                StartedAt = startedAt,
                UserMemo = memoTextBox.Text,
            };
            resultEntriesByScenarioId[currentScenario.ScenarioId] = currentEntry;

            TryActivateMainWindow();

            var config = new YMMKeyboardPlugin.Settings.ButtonConfig
            {
                ActionCategory = currentScenario.Category,
                ActionId = currentScenario.ActionId,
                ActionName = currentScenario.DisplayName,
                Parameter = BuildParameterString(currentScenario.Parameters),
            };

            var result = ActionExecutorRegistry.Execute(config, currentScenario.ScenarioId, "ActionTestWizard");
            currentEntry.ExecutionResult = result.ExecutionResult;
            currentEntry.ExecutionStatus = result.Status.ToString();
            currentEntry.ExecutionMessage = result.Message;
            currentEntry.ExecutorName = result.ExecutorName;
            currentEntry.RequestedCommandName = result.RequestedCommandName;
            currentEntry.ResolvedCommandName = result.ResolvedCommandName;
            currentEntry.ResolvedDisplayName = result.ResolvedDisplayName;
            currentEntry.ResolvedTextWithShortcut = result.ResolvedTextWithShortcut;
            currentEntry.CommandCandidates = result.CommandCandidates;
            currentEntry.NearCandidates = result.NearCandidates;
            currentEntry.CanExecute = result.CanExecute;
            currentEntry.ExecuteResult = result.ExecuteResult;
            currentEntry.TargetWindowTitle = result.TargetWindowTitle;
            currentEntry.ErrorMessage = result.ErrorMessage;
            currentEntry.ResolvedPropertyName = result.ResolvedPropertyName;
            currentEntry.BeforeValue = result.BeforeValue;
            currentEntry.AfterValue = result.AfterValue;
            currentEntry.ExceptionType = result.ExceptionType;
            currentEntry.ExceptionMessage = result.ExceptionMessage;
            currentEntry.StackTrace = result.StackTrace;
            currentEntry.LogFilePath = result.LogFilePath;
            currentEntry.FinishedAt = DateTimeOffset.Now;
            currentEntry.ElapsedSeconds = Math.Max(0, (currentEntry.FinishedAt - startedAt).TotalSeconds);
            currentEntry.UserMemo = memoTextBox.Text;
            isDirty = true;

            executionStatusValueTextBlock.Text = GetExecutionStatusText(currentEntry);
            executionMessageValueTextBlock.Text = GetExecutionMessageText(currentEntry);
            saveStatusTextBlock.Text = "実行しました。結果を入力して保存してください。";
            UpdateSummary();
        }
        finally
        {
            isExecuting = false;
            UpdateButtons();
        }
    }

    private static string BuildParameterString(IReadOnlyDictionary<string, string> parameters)
    {
        if (parameters.Count == 0)
            return string.Empty;

        return string.Join(";", parameters.Select(pair => $"{pair.Key}={pair.Value}"));
    }

    private static void TryActivateMainWindow()
    {
        try
        {
            var mainWindow = Application.Current?.MainWindow;
            if (mainWindow is null)
                return;

            if (mainWindow.WindowState == WindowState.Minimized)
                mainWindow.WindowState = WindowState.Normal;

            mainWindow.Activate();
            mainWindow.Focus();
        }
        catch
        {
        }
    }

    private void RecordOutcome(ActionTestResultOutcome outcome)
    {
        if (currentScenario is null || currentEntry is null || isExecuting)
            return;

        currentEntry.Result = outcome.ToString();
        currentEntry.UserResult = outcome.ToString();
        currentEntry.UserMemo = memoTextBox.Text;
        if (currentEntry.FinishedAt == default)
            currentEntry.FinishedAt = DateTimeOffset.Now;
        currentEntry.ElapsedSeconds = Math.Max(0, (currentEntry.FinishedAt - currentEntry.StartedAt).TotalSeconds);
        isDirty = true;

        executionStatusValueTextBlock.Text = GetExecutionStatusText(currentEntry);
        executionMessageValueTextBlock.Text = GetExecutionMessageText(currentEntry);
        saveStatusTextBlock.Text = $"結果を記録しました: {outcome}";

        UpdateSummary();
        UpdateButtons();
    }

    private void SuccessButton_OnClick(object sender, RoutedEventArgs e) => RecordOutcome(ActionTestResultOutcome.Success);
    private void FailureButton_OnClick(object sender, RoutedEventArgs e) => RecordOutcome(ActionTestResultOutcome.Failure);
    private void SkippedButton_OnClick(object sender, RoutedEventArgs e) => RecordOutcome(ActionTestResultOutcome.Skipped);
    private void UnconfirmedButton_OnClick(object sender, RoutedEventArgs e) => RecordOutcome(ActionTestResultOutcome.Unconfirmed);

    private void PreviousButton_OnClick(object sender, RoutedEventArgs e) => MoveSelection(-1);
    private void NextButton_OnClick(object sender, RoutedEventArgs e) => MoveSelection(1);

    private void MoveSelection(int delta)
    {
        if (scenarioItems.Count == 0 || isExecuting)
            return;

        if (!PromptBeforeLeavingCurrentScenario())
            return;

        var targetIndex = Math.Clamp(currentIndex + delta, 0, scenarioItems.Count - 1);
        scenarioListBox.SelectedIndex = targetIndex;
        scenarioListBox.ScrollIntoView(scenarioListBox.SelectedItem);
    }

    private bool PromptBeforeLeavingCurrentScenario()
    {
        if (currentScenario is null)
            return true;

        var hasOutcome = currentEntry is not null && !string.IsNullOrWhiteSpace(currentEntry.Result);
        if (!isDirty && hasOutcome)
            return true;

        if (isDirty)
        {
            var confirm = MessageBox.Show(
                "未保存の変更があります。保存してから移動しますか？",
                Title,
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Question);

            if (confirm == MessageBoxResult.Cancel)
                return false;

            if (confirm == MessageBoxResult.Yes)
                return SaveResultsInternal();

            return true;
        }

        var nextConfirm = MessageBox.Show(
            "結果が未入力です。このまま次のシナリオへ移動しますか？",
            Title,
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        return nextConfirm == MessageBoxResult.Yes;
    }

    private void SaveButton_OnClick(object sender, RoutedEventArgs e)
    {
        SaveResultsInternal();
    }

    private bool SaveResultsInternal()
    {
        if (scenarioItems.Count == 0)
            return true;

        SaveCurrentMemoToEntry();

        run.Results.Clear();
        foreach (var scenario in scenarioItems)
        {
            if (resultEntriesByScenarioId.TryGetValue(scenario.ScenarioId, out var entry)
                && (!string.IsNullOrWhiteSpace(entry.Result) || !string.IsNullOrWhiteSpace(entry.UserMemo) || !string.IsNullOrWhiteSpace(entry.ExecutionStatus)))
            {
                run.Results.Add(entry);
            }
        }

        var jsonPath = ActionTestResultStore.Save(run);
        var mdPath = Path.ChangeExtension(jsonPath, ".md");
        saveStatusTextBlock.Text = $"結果を保存しました:\n{jsonPath}\n{mdPath}";
        isDirty = false;
        UpdateButtons();
        return true;
    }

    private void SaveCurrentMemoToEntry()
    {
        if (currentEntry is null)
            return;

        currentEntry.UserMemo = memoTextBox.Text;
    }

    private void InterruptButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (!PromptToClose())
            return;

        Close();
    }

    private bool PromptToClose()
    {
        if (!isDirty)
            return true;

        var confirm = MessageBox.Show(
            "保存していない変更があります。保存して終了しますか？",
            Title,
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Question);

        if (confirm == MessageBoxResult.Cancel)
            return false;

        if (confirm == MessageBoxResult.Yes)
            return SaveResultsInternal();

        return true;
    }

    protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
    {
        if (!PromptToClose())
        {
            e.Cancel = true;
            return;
        }

        base.OnClosing(e);
    }

    private void UpdateButtons()
    {
        var hasScenario = currentScenario is not null;
        var canRecordOutcome = currentEntry is not null && (!string.IsNullOrWhiteSpace(currentEntry.ExecutionStatus) || !string.IsNullOrWhiteSpace(currentEntry.Result));

        startButton.IsEnabled = hasScenario && !isExecuting;
        successButton.IsEnabled = canRecordOutcome && !isExecuting;
        failureButton.IsEnabled = canRecordOutcome && !isExecuting;
        skippedButton.IsEnabled = canRecordOutcome && !isExecuting;
        unconfirmedButton.IsEnabled = canRecordOutcome && !isExecuting;
        previousButton.IsEnabled = scenarioItems.Count > 0 && !isExecuting;
        nextButton.IsEnabled = scenarioItems.Count > 0 && !isExecuting;
        saveButton.IsEnabled = isDirty && !isExecuting;
        interruptButton.IsEnabled = !isExecuting;
    }

    private void LoadLatestResults(ActionTestRun? latest)
    {
        if (latest is null)
            return;

        foreach (var entry in latest.Results)
        {
            if (string.IsNullOrWhiteSpace(entry.ScenarioId))
                continue;

            if (string.IsNullOrWhiteSpace(entry.UserResult))
                entry.UserResult = entry.Result;

            resultEntriesByScenarioId[entry.ScenarioId] = entry;
        }
    }

    private static readonly Brush CardBorderBrush = new SolidColorBrush(Color.FromRgb(0xC6, 0xC6, 0xC6));
    private static readonly Brush MutedTextBrush = new SolidColorBrush(Color.FromRgb(0x66, 0x66, 0x66));
}
