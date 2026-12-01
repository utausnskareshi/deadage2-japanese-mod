using System.Windows;
using System.Windows.Input;
using DeadAge2JP.Core.Steam;

namespace DeadAge2JP.Patcher;

/// <summary>
/// Steam 版と GOG 版の両方が見つかったときに、日本語化するゲームを選ぶ画面。
/// 「選ぶ」（またはダブルクリック）で DialogResult = true、キャンセル・閉じるで false になる。
/// </summary>
public partial class GameSelectWindow : Window
{
    public GameSelectWindow(IReadOnlyList<GameInstallation> installations)
    {
        ArgumentNullException.ThrowIfNull(installations);
        if (installations.Count == 0)
        {
            throw new ArgumentException("選べるゲームがありません。", nameof(installations));
        }
        InitializeComponent();
        GameList.ItemsSource = installations;
        GameList.SelectedIndex = 0;
        Loaded += (_, _) => GameList.Focus();
    }

    /// <summary>選ばれたゲーム（「選ぶ」を押す前は null）。</summary>
    public GameInstallation? SelectedGame { get; private set; }

    private void OnSelectClick(object sender, RoutedEventArgs e) => Accept();

    private void OnListDoubleClick(object sender, MouseButtonEventArgs e) => Accept();

    /// <summary>選択中の項目で確定する（何も選ばれていなければ何もしない）。</summary>
    private void Accept()
    {
        if (GameList.SelectedItem is not GameInstallation game)
        {
            return;
        }
        SelectedGame = game;
        DialogResult = true;
    }
}
