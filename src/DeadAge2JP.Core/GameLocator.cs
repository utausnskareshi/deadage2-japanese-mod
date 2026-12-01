using DeadAge2JP.Core.Gog;
using DeadAge2JP.Core.Steam;

namespace DeadAge2JP.Core;

/// <summary>検出結果（見つかったすべてのインストールと、探索した場所の記録）。</summary>
/// <param name="Installations">見つかったインストール（Steam 版、GOG 版の順。無ければ空）。</param>
/// <param name="Diagnostics">探索した場所と結果のログ（エラー報告・ログファイル用）。</param>
public sealed record GameSearchResult(IReadOnlyList<GameInstallation> Installations, IReadOnlyList<string> Diagnostics);

/// <summary>
/// Steam 版と GOG 版の両方から Dead Age 2 を探す。
/// 両方が入っている PC もあるため、見つかったものをすべて返し、どれを使うかは呼び出し側（画面・CLI）が決める。
/// </summary>
public static class GameLocator
{
    /// <summary>このPCから Steam 版と GOG 版を探す。</summary>
    public static GameSearchResult LocateAll() => Combine(SteamGameLocator.Locate(), GogGameLocator.Locate());

    /// <summary>
    /// 配信元ごとの検出結果を 1 つにまとめる純粋関数（同じフォルダが重なった場合は先の結果だけ残す）。
    /// </summary>
    public static GameSearchResult Combine(params GameLocateResult[] results)
    {
        ArgumentNullException.ThrowIfNull(results);
        var installations = results
            .Select(result => result.Installation)
            .OfType<GameInstallation>()
            .DistinctBy(game => Path.TrimEndingDirectorySeparator(Path.GetFullPath(game.RootDir)), StringComparer.OrdinalIgnoreCase)
            .ToList();
        var diagnostics = results.SelectMany(result => result.Diagnostics).ToList();
        return new GameSearchResult(installations, diagnostics);
    }

    /// <summary>
    /// 指定フォルダを Dead Age 2 のゲームフォルダとして検証して返す（手動指定や CLI 用）。
    /// goggame-{製品 ID}.info があれば GOG 版、無ければ Steam 版として扱う。ゲームのフォルダでなければ null。
    /// </summary>
    public static GameInstallation? FromDirectory(string rootDir) =>
        GogGameLocator.FromDirectory(rootDir) ?? SteamGameLocator.FromDirectory(rootDir);
}
