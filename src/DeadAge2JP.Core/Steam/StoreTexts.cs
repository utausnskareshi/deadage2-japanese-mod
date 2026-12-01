namespace DeadAge2JP.Core.Steam;

/// <summary>
/// 配信元（Steam・GOG）ごとの表示名と案内文を作る純粋関数。
/// <para>
/// エラー時の「ゲームのファイルを元に戻す方法」は配信元で手順が違うため、案内文を組み立てる側はここから受け取る。
/// Steam 版の文は、GOG 版の対応前とまったく同じ文面になるようにしてある（既存の案内を変えないため）。
/// GOG GALAXY の項目名は、GOG GALAXY 本体の日本語の表示（インストール管理・認証/修復...）に合わせている。
/// </para>
/// </summary>
public static class StoreTexts
{
    /// <summary>配信元の表示名（「Steam 版」「GOG 版」）。</summary>
    public static string StoreName(GameStore store) => store switch
    {
        GameStore.Steam => "Steam 版",
        GameStore.Gog => "GOG 版",
        _ => throw Unknown(store),
    };

    /// <summary>
    /// 配信元のクライアントの名前。「ほかのプログラムがファイルを使用中」の案内で、使用中になりうるプログラムとして挙げる。
    /// </summary>
    public static string ClientName(GameStore store) => store switch
    {
        GameStore.Steam => "Steam",
        GameStore.Gog => "GOG GALAXY",
        _ => throw Unknown(store),
    };

    /// <summary>
    /// ゲームのファイルを配信元の状態へ戻す操作（手順つき）。
    /// 「〜で元に戻してから」「〜を実行すると」のように、文の途中に続けて使う。
    /// </summary>
    public static string RepairAction(GameStore store) => store switch
    {
        GameStore.Steam => "Steam のライブラリで Dead Age 2 を右クリック →「プロパティ」→「インストール済みファイル」→「ゲームファイルの整合性を確認」",
        GameStore.Gog => "GOG GALAXY で Dead Age 2 のページを開き、「プレイ」の横のメニュー →「インストール管理」→「認証/修復...」" +
            "（GOG のインストーラーで入れた場合は、ゲームの入れ直し）",
        _ => throw Unknown(store),
    };

    /// <summary><see cref="RepairAction"/> の短い呼び名（同じ文の中で手順を繰り返さない場面に使う）。</summary>
    public static string RepairActionShort(GameStore store) => store switch
    {
        GameStore.Steam => "Steam の「ゲームファイルの整合性を確認」",
        GameStore.Gog => "GOG GALAXY の「認証/修復...」（GOG のインストーラーで入れた場合は、ゲームの入れ直し）",
        _ => throw Unknown(store),
    };

    /// <summary>
    /// 配信元が分からない場面（壊れた適用記録を読んだときなど）の案内。両方の操作を並べる。
    /// </summary>
    public static string RepairActionAnyStore =>
        $"Steam 版は{RepairAction(GameStore.Steam)}、GOG 版は{RepairActionShort(GameStore.Gog)}";

    /// <summary>
    /// 配信元と版の説明（例: 「Steam 版（ビルド 20299076）」「GOG 版 1.118-fix（ビルド 59053657386976200）」）。
    /// </summary>
    public static string Describe(GameInstallation game)
    {
        ArgumentNullException.ThrowIfNull(game);
        var details = new List<string> { game.BuildId is null ? "ビルド不明" : $"ビルド {game.BuildId}" };
        if (game.BetaBranch is not null)
        {
            details.Add($"ベータ: {game.BetaBranch}");
        }
        var version = string.IsNullOrWhiteSpace(game.Version) ? string.Empty : " " + game.Version;
        return $"{StoreName(game.Store)}{version}（{string.Join("、", details)}）";
    }

    private static ArgumentOutOfRangeException Unknown(GameStore store) =>
        new(nameof(store), store, "未知の配信元です。");
}
