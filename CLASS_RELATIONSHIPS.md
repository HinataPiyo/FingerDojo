# クラス関係図

`Assets/Scripts` の現在の C# 定義をもとに、主な所有・参照・継承・イベント連携を整理しています。互換用の旧名は、現行の責務を持つ型と区別して記載しています。

## 戦闘

```mermaid
flowchart TD
  Bridge[BattleSceneBridge\nシーン接続・有効期間管理]
  Session[BattleSession\n試合進行・行動要求]
  LegacyRoot[BattleRoot\n互換用派生型]
  Context[CombatantContext ×2\nキャラクター実行時データ]
  FSM[CombatStateMachine\n状態遷移・時間管理]
  Stats[CombatantStats\n体力]
  DataSO[CombatantDataSO\nキャラクター設定アセット]
  Data[CombatantData\n初期値・行動時間]
  ActionResolver[CombatActionResolver\n攻撃解決の入口]
  LegacyResolver[TechniqueController\n互換用派生型]
  DamageResolver[CombatResolver\nダメージ適用]
  Finger[CombatState.FingerStrike\n指撃通知]
  Counter[CombatState.Counter\nカウンター結果通知]
  Rest[CombatState.Rest\n休憩通知]
  Break[CombatState.Break\nブレイク回数・状態通知]
  Taunt[CombatState.Taunt\n煽り状態通知]
  Technique[CombatState.Technique\n技の開始・入力・結果通知]
  Input[PlayerCommandInput\nプレイヤー操作]
  View[CombatantView ×2\nアニメーション・UI反映]
  FingerQTE[FingerStrikeQTE\n指撃タイミング判定]
  TechniqueQTE[TechniquteQTE\n技の順序入力判定]
  Health[HealthSlider\n体力バー表示]
  Scope[EventSubscriptionScope\n購読登録・一括解除]
  Camera[CameraShake\nカメラ振動]

  Bridge -->|生成| Session
  Bridge -->|OnEnableで接続／OnDisableで解除| Scope
  Scope -->|解除を管理| Session
  Scope -->|解除を管理| FingerQTE
  Scope -->|解除を管理| TechniqueQTE
  Bridge -->|Bind／Unbind| Input
  Bridge -->|Bind／Unbind| View
  Bridge -->|データ参照| DataSO
  DataSO -->|保持| Data
  Session -->|生成・所有| Context
  Session -->|所有| ActionResolver
  LegacyRoot -.->|互換継承| Session
  LegacyResolver -.->|互換継承| ActionResolver
  Session -->|行動要求・Tick| Context
  Input -->|RequestAction| Session
  Context -->|状態遷移・Tick| FSM
  Context -->|生成・所有| Stats
  Context -->|生成・所有| Finger
  Context -->|生成・所有| Counter
  Context -->|生成・所有| Rest
  Context -->|生成・所有| Break
  Context -->|生成・所有| Taunt
  Context -->|生成・所有| Technique
  Context -->|初期値参照| Data
  View -->|購読・表示| Context
  View -->|体力UI更新| Health
  Finger -->|開始通知| Bridge
  FingerQTE -->|判定確定| Bridge
  Technique -->|開始通知| Bridge
  TechniqueQTE -->|選択・成功・失敗| Bridge
  Bridge -->|入力・結果を中継| Technique
  ActionResolver -->|生成・適用| DamageResolver
  ActionResolver -->|指撃時に呼出| Camera
  DamageResolver -->|体力・状態更新| Context
```

`BattleSession`、`CombatStateMachine`、`CombatActionResolver` が実行時の主な責務名です。`BattleRoot` と `TechniqueController` は旧呼び出し元向けの互換派生型です。`CombatantContext.StateChanged` はFSMの状態変更通知を転送し、旧 `CommandChanged` も互換イベントとして同じ通知を受け取ります。

### 状態・イベントの流れ

```mermaid
sequenceDiagram
  participant UI as PlayerCommandInput
  participant Session as BattleSession
  participant Context as CombatantContext
  participant FSM as CombatStateMachine
  participant View as CombatantView
  participant QTE as TechniquteQTE
  UI->>Session: RequestAction
  Session->>Context: TryTransitionTo
  Context->>FSM: TryTransitionTo
  FSM-->>View: StateChanged
  Session-->>Context: 行動開始通知
  Context-->>QTE: TechniqueStarted（技の場合）
  QTE-->>Session: 成功／失敗結果
  Session-->>Context: Technique.Success／Fail
  Context-->>View: TechniqueSucceeded／Failed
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
| `BattleSceneBridge` | Inspector参照からセッションを作り、QTE・入力・Viewを接続する。`OnEnable` で購読し、`OnDisable` で一括解除する。 |
| `BattleSession` | Self／Opponentを生成し、行動要求を受け付け、両者を毎フレーム更新する。 |
| `BattleRoot` | `BattleSession` の互換用派生型。 |
| `CombatantContext` | 1キャラクター分のデータ、体力、各行動通知器、FSMを所有する。Break通知を受けてブレイク状態へ遷移する。 |
| `CombatStateMachine` | 現在状態、遷移可否、状態時間を管理し、状態変更を通知する。期限切れ時の状態別処理はContextへ委譲する。 |
| `CombatantContext.CombatantStats` | 最大体力と現在体力を管理し、ダメージ適用後に `HealthChanged` を通知する。 |
| `CombatActionResolver` | 指撃命中やビーム着弾を `CombatResolver` に渡す。指撃時はカメラ振動も呼び出す。 |
| `TechniqueController` | `CombatActionResolver` の互換用派生型。 |
| `CombatResolver` | 攻撃側威力からダメージを適用し、カウンター中・技中の被弾ルールを処理する。 |
| `CombatState.FingerStrike` | 指撃の開始・終了を通知し、威力を保持する。 |
| `CombatState.Counter` | カウンター開始・成功・失敗を通知し、反撃ダメージ倍率を提供する。 |
| `CombatState.Rest` | 休憩の開始・終了を通知する。回復量の適用は未実装。 |
| `CombatState.Break` | ブレイク残数、リセット、ブレイク突入・解除を通知する。 |
| `CombatState.Taunt` | 煽り状態の開始・終了を通知する。 |
| `CombatState.Technique` | 技開始、モーション選択、成功、失敗をイベントで通知する。旧イベント名は互換エイリアス。 |
| `EventSubscriptionScope` | イベントへの追加・解除処理を対で登録し、破棄時に逆順で解除する。 |
| `CombatantDataSO` / `CombatantData` | ScriptableObjectとデータ型でキャラクター初期値、行動時間を提供する。 |
| `PlayerCommandInput` | UI Buttonを行動要求に変換し、状態変更に合わせてボタン操作可否を更新する。 |
| `CombatantView` | ContextイベントをAnimator、エフェクト、体力・ブレイクUIへ反映する。購読はBind／Unbind単位で管理する。 |
| `FingerStrikeQTE` | バーを動かし、停止位置の評価を `OnTimingDecided` で通知する。 |
| `TechniquteQTE` | 技の入力順を表示・判定し、選択・成功・失敗を通知する。Button listenerは再初期化時と破棄時に個別解除する。 |
| `HealthSlider` | 現在体力と遅れて追従する体力バーを表示する。 |

### 共通・タイトル・その他UI

| クラス | 概要 |
|---|---|
| `SceneSingleton<T>` | シーン内の重複を抑止し、型ごとの `Instance` を管理する基底クラス。 |
| `GameManager` / `GameState` | ゲーム終了フラグと状態enumを定義する。GameStateの遷移処理は現状限定的。 |
| `TitleUIManager` | ホームCanvasと難易度Canvasの表示を切り替える。 |
| `SelectDifficultyButton` | 押下時にタイトル画面から難易度選択画面へ切り替える。 |
| `DifficultyButton` | 難易度ボタンのクリックを受ける。設定処理は未実装。 |
| `BackButton` | 難易度画面から戻る、またはシーン番号0をロードする。 |
| `AudioManager` | タグを指定してSE／BGMを再生する。 |
| `AudioListSO` / `AudioTag` | SE・BGMのタグと `AudioClip` の対応をアセットで保持する。 |
| `CameraShake` | CinemachineのPerlin振動強度を一定時間変更する。 |
| `WorldCanvasController` / `TakeDamageUI` | ダメージ表示を生成し、数値を設定する。 |
| `TimingBarController` | タイミングバーを動かし、停止位置に応じた表示を行う旧系統のQTE制御。 |
| `CommandTimingQTE` | ポインター押下を旧タイミングバー制御へ渡すQTEボタン。 |
| `TimingText` | 判定テキストのアニメーション終了時に自身を隠す。 |
| `EffectEvents` | エフェクトGameObjectを設定時間後、またはイベント呼出時に破棄する。 |
| `AnimationDisable` | GameObjectを破棄または非表示にするAnimation Event用部品。 |
| `EasingConst` | 0〜1の値にEaseIn／EaseOutのべき乗変換を適用する。 |
| `AnimationClipUtility` | AnimationClipの編集・変換を補助する静的Editorユーティリティ。 |

### 列挙型

`CombatantSide` はSelf／Opponent、`StateType` はキャラクター状態、`DamageKind` はダメージ種別、`GameState` はゲーム状態、`FingerStrikeQTE.TimingGrade` は指撃QTE評価を表します。

> `TimingBarController`／`CommandTimingQTE` は旧QTE系です。現在の戦闘接続では `FingerStrikeQTE` と `TechniquteQTE` を `BattleSceneBridge` が接続します。
