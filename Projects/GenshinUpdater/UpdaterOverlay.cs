using Godot;

namespace GenshinUpdater;

internal sealed partial class BlockingInput : Control
{
    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventKey or InputEventJoypadButton or InputEventJoypadMotion)
        {
            GetViewport()?.SetInputAsHandled();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        GetViewport()?.SetInputAsHandled();
    }

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        GetViewport()?.SetInputAsHandled();
    }
}

internal sealed partial class UpdaterOverlay : CanvasLayer
{
    public event Action? RetryRequested;
    public event Action? ExitRequested;

    readonly Label _status;
    readonly Label _detail;
    readonly Label _progressLabel;
    readonly ProgressBar _progress;
    readonly Button _retryButton;
    readonly Button _exitButton;

    public UpdaterOverlay()
    {
        Name = "GenshinUpdaterOverlay";
        Layer = 128;
        ProcessMode = Node.ProcessModeEnum.Always;

        var root = new BlockingInput
        {
            Name = "Blocker",
            MouseFilter = Control.MouseFilterEnum.Stop,
            ProcessMode = Node.ProcessModeEnum.Always
        };
        AddChild(root);
        root.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var backdrop = new ColorRect
        {
            Color = new Color("070a12"),
            MouseFilter = Control.MouseFilterEnum.Stop
        };
        root.AddChild(backdrop);
        backdrop.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        root.AddChild(center);
        center.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var panel = new PanelContainer
        {
            MouseFilter = Control.MouseFilterEnum.Stop,
            CustomMinimumSize = new Vector2(820, 0)
        };
        panel.AddThemeStyleboxOverride("panel", BuildPanelStyle());
        center.AddChild(panel);

        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 14);
        panel.AddChild(box);

        box.AddChild(MakeLabel("原神模组自动更新", 32, "f2cd88", false));
        box.AddChild(MakeLabel("检测到受管模组需要更新。更新完成前无法进入游戏，请保持网络连接。", 17, "aeb9cc", false));

        _status = MakeLabel("正在准备…", 22, "fff2dd", false);
        box.AddChild(_status);

        _detail = MakeLabel("", 15, "9fb0c8", true);
        _detail.Visible = false;
        box.AddChild(_detail);

        _progress = new ProgressBar
        {
            MinValue = 0,
            MaxValue = 100,
            Value = 0,
            ShowPercentage = false,
            CustomMinimumSize = new Vector2(0, 24),
            Visible = false,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        box.AddChild(_progress);

        _progressLabel = MakeLabel("", 15, "d7c49e", false);
        _progressLabel.Visible = false;
        box.AddChild(_progressLabel);

        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.End };
        buttons.AddThemeConstantOverride("separation", 16);
        box.AddChild(buttons);

        _retryButton = MakeButton("重试更新");
        _retryButton.Visible = false;
        _retryButton.Pressed += () => RetryRequested?.Invoke();
        buttons.AddChild(_retryButton);

        _exitButton = MakeButton("退出游戏");
        _exitButton.Visible = false;
        _exitButton.Pressed += () => ExitRequested?.Invoke();
        buttons.AddChild(_exitButton);
    }

    public override void _Process(double delta)
    {
        var parent = GetParent();
        if (parent == null) return;
        var last = parent.GetChildCount() - 1;
        if (last >= 0 && GetIndex() != last) parent.MoveChild(this, last);
    }

    public void BeginChecking(string status)
    {
        _status.Text = status;
        _detail.Text = "";
        _detail.Visible = false;
        _progress.Visible = false;
        _progressLabel.Visible = false;
        _progress.Value = 0;
        _retryButton.Visible = false;
        _exitButton.Visible = false;
    }

    public void SetStatus(string status) => _status.Text = status;

    public void SetDetail(string detail)
    {
        _detail.Text = detail ?? "";
        _detail.Visible = !string.IsNullOrEmpty(_detail.Text);
    }

    public void ShowProgress(string label, double percent)
    {
        _progress.Visible = true;
        _progressLabel.Visible = true;
        _progressLabel.Text = label;
        _progress.Value = Math.Clamp(percent, 0, 100);
    }

    public void HideProgress()
    {
        _progress.Visible = false;
        _progressLabel.Visible = false;
    }

    public void ShowBuildingPlan()
    {
        _status.Text = "全部文件已下载并校验完成，正在启动更新程序…";
        _detail.Visible = false;
        HideProgress();
    }

    public void ShowLaunching()
    {
        _status.Text = "更新已准备就绪，游戏即将自动重启";
        _detail.Text = "请稍候，更新程序会在游戏退出后完成文件替换并重新启动游戏。";
        _detail.Visible = true;
        HideProgress();
        _retryButton.Visible = false;
        _exitButton.Visible = false;
    }

    public void ShowError(string message)
    {
        _status.Text = "更新失败";
        SetDetail(message);
        HideProgress();
        _retryButton.Visible = true;
        _exitButton.Visible = true;
        _retryButton.GrabFocus();
    }

    public void CloseOverlay()
    {
        QueueFree();
    }

    static Label MakeLabel(string text, int fontSize, string color, bool arbitraryWrap)
    {
        var label = new Label
        {
            Text = text,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            AutowrapMode = arbitraryWrap ? TextServer.AutowrapMode.Arbitrary : TextServer.AutowrapMode.WordSmart
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", new Color(color));
        return label;
    }

    static Button MakeButton(string text)
    {
        var button = new Button
        {
            Text = text,
            CustomMinimumSize = new Vector2(190, 54)
        };
        button.AddThemeFontSizeOverride("font_size", 20);
        return button;
    }

    static StyleBoxFlat BuildPanelStyle()
    {
        return new StyleBoxFlat
        {
            BgColor = new Color("121826f7"),
            BorderColor = new Color("d9ae69"),
            BorderWidthLeft = 1,
            BorderWidthRight = 1,
            BorderWidthTop = 1,
            BorderWidthBottom = 1,
            CornerRadiusTopLeft = 14,
            CornerRadiusTopRight = 14,
            CornerRadiusBottomLeft = 14,
            CornerRadiusBottomRight = 14,
            ContentMarginLeft = 42,
            ContentMarginRight = 42,
            ContentMarginTop = 34,
            ContentMarginBottom = 34
        };
    }
}
