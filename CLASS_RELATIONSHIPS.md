# クラス関係図

`Assets/Scripts` の C# 定義をもとに、継承・所有・参照／イベント連携を整理しています。矢印のラベルは関係の種類です。

## 戦闘

```mermaid
flowchart TD
  Bridge[BattleSceneBridge\nシーン接続・試合開始]
  Root[BattleRoot\n戦闘ルール・コマンド受付]
  Context[CombatantContext ×2\n各キャラの状態]
  Stats[CombatantStats\n体力]
  DataSO[CombatantDataSO\nキャラ設定アセット]
  Data[CombatantData\n体力・威力など]
  Technique[TechniqueController\n攻撃結果の進行]
  Resolver[CombatResolver\nダメージ計算・適用]
  Finger[CombatState.FingerStrike\n指撃状態・通知]
  Counter[CombatState.Counter\nカウンター通知]
  Rest[CombatState.Rest\n休憩通知]
  Break[CombatState.Break\nブレイク回数・通知]
  Input[PlayerCommandInput\nプレイヤー入力]
  View[CombatantView ×2\nアニメーション・UI反映]
  QTE[FingerStrikeQTE\n指撃タイミング判定]
  Health[HealthSlider\n体力バー表示]
  Camera[CameraShake\nカメラ振動]
  Bridge -->|生成・更新| Root
  Bridge -->|参照| Input
  Bridge -->|Bind| View
  Bridge -->|開始・判定イベント| QTE
  Bridge -->|データ参照| DataSO
  DataSO -->|保持| Data
  Root -->|生成・所有| Context
  Root -->|所有| Technique
  Root -->|コマンド受付・Tick| Context
  Context -->|生成・所有| Stats
  Context -->|生成・所有| Finger
  Context -->|生成・所有| Counter
  Context -->|生成・所有| Rest
  Context -->|生成・所有| Break
  Context -->|初期値参照| Data
  Input -->|コマンド要求| Root
  View -->|購読・表示| Context
  View -->|体力UI更新| Health
  QTE -->|判定イベント| Bridge
  Technique -->|生成・適用| Resolver
  Resolver -->|体力・状態更新| Context
  Technique -->|指撃時に呼出| Camera
```

## 共通基盤・タイトル・UI・音声

```mermaid
flowchart TD
  Singleton[SceneSingleton<T>\nシーン単位のSingleton基底]
  GM[GameManager\nゲーム終了状態]
  Title[TitleUIManager\nタイトル画面切替]
  Audio[AudioManager\nSE・BGM再生]
  Shake[CameraShake\nカメラ振動]
  Select[SelectDifficultyButton\n難易度画面へ]
  Diff[DifficultyButton\n難易度ボタン]
  Back[BackButton\n戻る・ホーム遷移]
  AudioList[AudioListSO\n音声タグ一覧]
  AudioTag[AudioTag\nタグとAudioClip]
  Timing[TimingBarController\n旧タイミングバー制御]
  TimingText[TimingText\n判定テキストを閉じる]
  CmdQTE[CommandTimingQTE\n旧QTEボタン]
  World[WorldCanvasController\nダメージ表示生成]
  Damage[TakeDamageUI\nダメージ数値表示]
  Effect[EffectEvents\nエフェクト破棄]
  Anim[AnimationDisable\n破棄・非表示]
  Ease[EasingConst\nイージング計算]
  Singleton -->|継承| GM
  Singleton -->|継承| Title
  Singleton -->|継承| Audio
  Singleton -->|継承| Shake
  Select -->|画面切替を依頼| Title
  Back -->|画面切替を依頼| Title
  Audio -->|音声検索| AudioList
  AudioList -->|配列要素| AudioTag
  CmdQTE -->|操作| Timing
  Timing -->|補助計算| Ease
  TimingText -.->|タイミング表示部品| Timing
  World -->|生成・設定| Damage
```

## クラス概要

### 戦闘

| クラス | 概要 |
|---|---|
| `BattleSceneBridge` | Inspector 参照を使って試合ロジック、入力、QTE、両者の表示を結び、毎フレーム更新する。 |
| `BattleRoot` | Self／Opponent の状態を作り、コマンド要求を検証・振り分けし、両者を更新する。 |
| `CombatantContext` | 1キャラ分のデータ、現在行動、体力や各行動コントローラーを保持する。 |
| `CombatantContext.CombatantStats` | 最大体力と現在体力を管理し、ダメージ適用時に通知する。 |
| `TechniqueController` | 指撃命中やビーム着弾をダメージ解決へ渡す。 |
| `CombatResolver` | 攻撃威力を使ってダメージを適用し、カウンター中なら反撃処理を行う。 |
| `CombatState.FingerStrike` | 指撃威力を持ち、開始／終了をイベント通知する。 |
| `CombatState.Counter` | カウンター開始・成功を通知し、反撃ダメージ倍率を定義する。 |
| `CombatState.Rest` | 休憩開始・終了を通知する。現状、回復処理は実装されていない。 |
| `CombatState.Break` | ブレイク回数の増減・リセットとブレイク状態を通知する。 |
| `CombatantDataSO` / `CombatantData` | ScriptableObject としてキャラの初期ステータス、行動時間などを提供する。 |
| `PlayerCommandInput` | UI ボタン操作を `BattleRoot` の Self 向けコマンド要求に変換する。 |
| `CombatantView` | 状態イベントをアニメーション、エフェクト、体力・ブレイク UI に反映する。 |
| `FingerStrikeQTE` | バー位置を動かし、停止位置を判定して結果イベントを通知する。 |
| `HealthSlider` | 現在体力と遅れて追従する体力バーを表示する。 |

### 共通・タイトル・その他 UI

| クラス | 概要 |
|---|---|
| `SceneSingleton<T>` | シーン内の重複を抑止し、型ごとの `Instance` を管理する基底クラス。 |
| `GameManager` / `GameState` | ゲーム終了フラグと状態 enum を定義する。GameState の遷移処理は現状限定的。 |
| `TitleUIManager` | ホーム Canvas と難易度 Canvas の表示を切り替える。 |
| `SelectDifficultyButton` | 押下時にタイトル画面から難易度選択画面へ切り替える。 |
| `DifficultyButton` | 難易度ボタンのクリックを受ける。設定処理は未実装。 |
| `BackButton` | 難易度画面から戻る、またはシーン番号 0 をロードする。 |
| `AudioManager` | タグを指定して SE／BGM を再生する。 |
| `AudioListSO` / `AudioTag` | SE・BGM のタグと `AudioClip` の対応をアセットで保持する。 |
| `CameraShake` | Cinemachine の Perlin 振動強度を一定時間変更する。 |
| `WorldCanvasController` / `TakeDamageUI` | ダメージ表示を生成し、数値を設定する。 |
| `TimingBarController` | タイミングバーを動かし、停止位置に応じた表示を行う旧系統の QTE 制御。 |
| `CommandTimingQTE` | ポインター押下を旧タイミングバー制御へ渡す QTE ボタン。 |
| `TimingText` | 判定テキストのアニメーション終了時に自身を隠す。 |
| `EffectEvents` | エフェクト GameObject を設定時間後、またはイベント呼出時に破棄する。 |
| `AnimationDisable` | GameObject を破棄または非表示にする Animation Event 用部品。 |
| `EasingConst` | 0〜1 の値に EaseIn／EaseOut のべき乗変換を適用する。 |
| `AnimationClipUtility` | AnimationClip の編集・変換を補助する静的 Editor ユーティリティ。 |

### 列挙型

`CombatantSide` は Self／Opponent、`StateType` は行動状態、`DamageKind` はダメージ種別、`GameState` はゲーム状態、`FingerStrikeQTE.TimingGrade` は QTE 評価を表します。

> `TimingBarController`／`CommandTimingQTE` は旧 QTE 系として独立しており、現在の戦闘接続図では `FingerStrikeQTE` が `BattleSceneBridge` に接続されています。
