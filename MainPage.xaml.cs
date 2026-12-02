using Regicide.Models;
using Regicide.ViewModels;

namespace Regicide;

public partial class MainPage : ContentPage
{
    private readonly GameViewModel _viewModel;

    public MainPage(GameViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
        _viewModel.AnimationRequested += PlayAnimationAsync;
    }

    private async Task PlayAnimationAsync(GameAnimationEvent anim)
    {
        try
        {
            switch (anim.Kind)
            {
                case AnimationKind.EnemyHit:
                    await Task.WhenAll(
                        AnimateFloatingTextAsync(anim.FloatingText, anim.HexColor),
                        ShakeAndFlashEnemyAsync(Color.FromArgb("#E63946")));

                    if (anim.FollowUpCounterAttack)
                    {
                        _viewModel.PlayCounterAttackSound();
                        await AnimateEnemyCounterAttackAsync();
                    }
                    break;

                case AnimationKind.EnemyDefeated:
                case AnimationKind.EnemyExactKill:
                    var flashColor = anim.Kind == AnimationKind.EnemyExactKill
                        ? Color.FromArgb("#FFD166")
                        : Color.FromArgb("#2EC4B6");

                    await Task.WhenAll(
                        AnimateFloatingTextAsync(anim.FloatingText, anim.HexColor),
                        AnimateEnemySwapAsync(flashColor));
                    break;

                case AnimationKind.EnemyCounterAttack:
                    await Task.WhenAll(
                        AnimateFloatingTextAsync(anim.FloatingText, anim.HexColor),
                        AnimateEnemyCounterAttackAsync());
                    break;

                case AnimationKind.PlayerDefended:
                    await Task.WhenAll(
                        AnimateFloatingTextAsync(anim.FloatingText, anim.HexColor),
                        PulseViewAsync(HandSection, 1.03));
                    break;

                case AnimationKind.JesterPlayed:
                    await Task.WhenAll(
                        AnimateFloatingTextAsync(anim.FloatingText, anim.HexColor),
                        WiggleRotateAsync(EnemyCardBorder));
                    break;

                case AnimationKind.InvalidMove:
                    await ShakeHorizontalAsync(ActionButtonsGrid, 8);
                    break;
            }
        } catch
        {
        }
    }

    private async Task AnimateFloatingTextAsync(string text, string hexColor)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;

        FloatingDamageLabel.CancelAnimations();
        FloatingDamageLabel.Text = text;
        FloatingDamageLabel.TextColor = Color.FromArgb(hexColor);
        FloatingDamageLabel.Opacity = 0;
        FloatingDamageLabel.Scale = 0.6;
        FloatingDamageLabel.TranslationY = 10;

        await Task.WhenAll(
            FloatingDamageLabel.FadeTo(1, 110, Easing.CubicOut),
            FloatingDamageLabel.ScaleTo(1.2, 130, Easing.SpringOut),
            FloatingDamageLabel.TranslateTo(0, -18, 150, Easing.CubicOut));

        await Task.Delay(260);

        await Task.WhenAll(
            FloatingDamageLabel.TranslateTo(0, -58, 280, Easing.CubicIn),
            FloatingDamageLabel.FadeTo(0, 280, Easing.CubicIn),
            FloatingDamageLabel.ScaleTo(0.95, 280));
    }

    private async Task ShakeAndFlashEnemyAsync(Color flashColor)
    {
        EnemyCardBorder.Stroke = new SolidColorBrush(flashColor);
        await Task.WhenAll(
            EnemyCardBorder.ScaleTo(0.95, 60),
            ShakeHorizontalAsync(EnemyCardBorder, 10));
        await EnemyCardBorder.ScaleTo(1.0, 90, Easing.SpringOut);
        EnemyCardBorder.Stroke = new SolidColorBrush(_viewModel.EnemyFrameColor);
    }

    private async Task AnimateEnemySwapAsync(Color flashColor)
    {
        EnemyCardBorder.Stroke = new SolidColorBrush(flashColor);
        await Task.WhenAll(
            EnemyCardBorder.ScaleTo(0.3, 180, Easing.CubicIn),
            EnemyCardBorder.FadeTo(0, 180));

        await Task.WhenAll(
            EnemyCardBorder.ScaleTo(1.06, 200, Easing.SpringOut),
            EnemyCardBorder.FadeTo(1, 180));

        await EnemyCardBorder.ScaleTo(1.0, 90);
        EnemyCardBorder.Stroke = new SolidColorBrush(_viewModel.EnemyFrameColor);
    }

    private async Task AnimateEnemyCounterAttackAsync()
    {
        EnemyCardBorder.Stroke = new SolidColorBrush(Color.FromArgb("#E76F51"));
        await EnemyCardBorder.TranslateTo(0, 24, 110, Easing.CubicIn);
        await Task.WhenAll(
            EnemyCardBorder.TranslateTo(0, 0, 160, Easing.CubicOut),
            ShakeHorizontalAsync(HandSection, 9));
        EnemyCardBorder.Stroke = new SolidColorBrush(_viewModel.EnemyFrameColor);
    }

    private static async Task ShakeHorizontalAsync(VisualElement view, double amplitude)
    {
        await view.TranslateTo(-amplitude, 0, 45);
        await view.TranslateTo(amplitude, 0, 45);
        await view.TranslateTo(-amplitude * 0.6, 0, 40);
        await view.TranslateTo(amplitude * 0.6, 0, 40);
        await view.TranslateTo(0, 0, 35);
    }

    private static async Task WiggleRotateAsync(VisualElement view)
    {
        await view.RotateTo(-5, 70);
        await view.RotateTo(5, 70);
        await view.RotateTo(-3, 60);
        await view.RotateTo(0, 60);
    }

    private static async Task PulseViewAsync(VisualElement view, double scale)
    {
        await view.ScaleTo(scale, 90, Easing.CubicOut);
        await view.ScaleTo(1.0, 110, Easing.CubicIn);
    }
}