# Scripts 構成ガイド

このフォルダには Unity の `MonoBehaviour`、戦闘ルール、データ定義、Editor 用ツールを置く。
新しい処理は用途別フォルダに置き、シーン参照を保つため、既存の公開クラス名・`.meta` GUID は移動や改名の前に確認する。

## フォルダ

| フォルダ | 役割 | 置くもの |
| --- | --- | --- |
| `Features/<機能>/` | 機能単位の新しい実装 | その機能のルート、状態、データ、表示連携 |
| `Features/Combat/State/` | Unity に依存しない戦闘状態と計算 | 試合内で生成するルールクラス |
| `Features/Combat/Presentation/` | Unity UI から戦闘モデルへの入力 | Button、入力変換 |
| `Features/Combat/View/` | 戦闘モデルの通知を画面へ反映 | Animator、Slider、QTE 表示 |
| `Core/` | 複数機能で共有する基盤 | Singleton、共有インターフェース |
| `Core/Constants/` | 共有定数・列挙型 | 状態やタグなど横断定義 |
| `Data/ScriptableObjects/` | Inspector で編集するアセット型 | 永続設定データと振る舞い定義 |
| `Player/`, `Enemy/`, `UI/` | 既存シーンで使われている旧構成 | 既存機能の保守。新規機能は原則 `Features` へ |
| `Animation/`, `Sound/`, `Utility/` | 共通表示・音・Editor 補助 | 再利用される横断処理 |

## 依存の向き

新しい戦闘実装は、入力/UI → `BattleSceneBridge` → `BattleRoot` / Context → ルール処理の順でつなぐ。
`State` は Unity UI やシーン上の GameObject を参照せず、View は HP やダメージのルールを決めない。
`BattleSceneBridge` はシーン上の参照を結び付け、イベントを登録した側が同じデリゲートを使って解除する。

## 命名と記述

- C# 型と ファイル名は PascalCase で一致させる。メソッド・プロパティも PascalCase、private フィールドは camelCase。
- Inspector 項目は `[Header]` と必要な `[Tooltip]` で編集意図を説明する。
- クラスの XML コメントには担当範囲と責務の境界を書く。公開メソッドには呼び出し条件・結果を記す。
- コメントは「何をするか」だけでなく、状態やイベント順序に依存する理由を説明する。コードから自明な逐語説明は避ける。
- 一時的な仕様メモや未実装例は、実装コメントとして残さず、Issue/設計資料へ移すか明確な TODO と担当範囲を付ける。

## 削除・移動の基準

Unity は C# からの参照以外に、Scene、Prefab、Animation Event、Inspector の UnityEvent から GUID 経由でスクリプトを参照する。
`rg` で名前が見つからないだけでは未使用と判断しない。`.meta` GUID を全 Scene/Prefab/Asset から検索し、参照がないことを確認してから削除する。
旧構成は新構成へ機能移行し、シーン参照も移し終えるまで保持する。移動時は `.cs` と `.meta` を一緒に扱い、GUID を維持する。

## 現状の移行メモ

`Features/Combat` は新しい試合単位の構成。`Player/`, `Enemy/`, `UI/`, `Combat/CombatCalculator.cs` には既存実装が残っており、Scene/Prefab から参照されるものを含む。
同じ機能が両方にある場合は、片方を未使用と決めつけず、`BattleScene` の実際の接続と機能移行状況を確認する。

