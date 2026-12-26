# 05 敵NPCロジック詳細設計

指撃完了通知欠落時の復帰とCounter後の確認手順は [11 Counter後の行動停止対策](./11_Counter後の行動停止対策.txt) を参照する。

固定の思考間隔・予告時間に関する記述は、[10 敵フェイントと行動時間設計](./10_敵フェイントと行動時間設計.txt)の範囲抽選へ更新する。フェイント終了後は相手の観測状態から一度だけ次の行動を判断する。

## 1. 文書の位置づけ

本書は敵NPC AIの詳細設計と実装状況を記録します。実装済みコード、変更仕様02で合意されたルール、未実施の統合検証、利用者確認待ちの事項を区別します。

### 仕様の優先順位

1. Techniqueの合意ルールは `Docs/仕様書/FingerDojo_変更仕様_02.txt` を正とする。
2. 現行コードは実行基盤の実態を示すが、合意ルールに沿っているとは限らない。コード上の差は「現行差分」として記録し、旧動作を合意仕様に読み替えない。
3. 敵AIの難易度と行動選択は [04 敵設計](./04_敵設計.md) の方針に従う。確認前の提案は本書では仮置きとする。

## 2. 整合性確認結果

### 2.1 確認した実行基盤

| 対象 | 現行確認 | 設計への影響 |
|---|---|---|
| 戦闘Session | `BattleSession.cs` 内の `BattleSession` が Self/Opponent の `CombatantContext`、行動要求、Tick、`CombatActionResolver` を所有 | 添付指示にある `BattleRoot` はクラス名ではない。接続先は `BattleSession` |
| Scene接続 | `BattleSceneBridge.Awake()` がSession生成、`OnEnable()` が入力・QTE・ViewをBindし、`Update()` からSession.Tickを呼ぶ | AIを別MonoBehaviourの独立Updateで動かさず、Sessionの更新系列に一つだけ接続する |
| Opponent入力 | `BattleSession.Tick` にあったSpace/B/VキーのOpponent操作処理を削除済み | Opponentの通常行動入口はAI Adapterに一本化 |
| Opponent View | BridgeはOpponent ViewをBindするが、Technique QTEイベントはSelfのみをQTE UIへ接続する | 合意どおりNPC TechniqueはQTE UIを使わず、モーション成功確率で処理する |
| 行動要求 | `RequestAction` はスタミナ費用の一部を確認するが、全状態の許可条件を共通化していない。Restは遷移結果を検査せず受理扱い | AI適格性チェックだけでは不十分。最終可否は共通戦闘ルール側で堅牢化する |
| 状態遷移 | `CombatStateMachine.TryTransitionTo` はBreakOut→Hitを拒否する以外、遷移先を広く許可する | Break/Hit/Technique中の割り込み条件を明示する必要がある |
| Technique中の被弾 | `CombatantContext.OnStateChanged` のTechnique.Cancel呼出しは現在コメントアウトされ、「一旦、攻撃を受けても中断しない」と記載 | 変更仕様02の「通常被弾ではTechniqueを継続」と方向は合う。ただしHP 0時停止やBreakCount非減少、QTE継続の全体保証は未確認 |
| Techniqueダメージ | `BattleSession` はSelf/Opponent双方のTechniqueApplyDamageを連撃Resolverへ結線。現行 `CombatResolver` は各段を通常適用し、Counter状態を検査しない | 初撃Counter分岐、反撃連撃、KO後停止をResolver側の一意な連撃処理として追加設計する |
| BreakCount | `Break` はデータ値を初期値とし、0以下で毎回Break通知を発行しうる。Opponent assetの初期値は2 | 変更仕様02の初期値3と異なる。二重Break通知を防ぐガードと合意値への調整が必要 |
| Taunt/ゲージ | `CombatantContext.Tick` はTaunt状態中にTechnique倍率を時間比例上昇。Opponentの初期倍率は0.25、上限1.25、Taunt1秒、増加量0.25 | 敵も同じGauge/Techniqueを使う方針。プレイヤーTauntによる敵攻撃意欲上昇と敵Technique成功確率はAI側の新ルール |
| Assembly定義 | EnemyAI.Core / Data / Presentationのasmdefを追加。既存CombatとBattleSceneBridgeはAssembly-CSharpのまま | Bridgeが境界アダプターとなり、AI asmdefからCombatへ依存しない |

### 2.2 仕様02との照合

次を敵AIと共通戦闘解決で満たすことを要件とします。

- Techniqueはブレイク条件なしで開始可能。TechniqueGaugeは0.25〜1.25、Tauntを1回分継続すると+0.25（上限Clamp）。開始時ゲージ値を倍率に用いる。
- 印/QTE中に被弾しても技を中断せず、被ダメージを適用し、BreakCountを減らさない。相手は攻撃を仕掛ける。攻撃可能状態でない敵は、次の判断機会に攻撃を優先する案とする。
- Technique QTE失敗/時間切れは即終了し、発動者BreakCountを1減らす。
- 5連撃通常命中では防御側BreakCountを減らさない。
- 5連撃初撃をCounterされたらTechnique側ダメージを無効化し、発動者が軽減反撃の5連撃を受け、発動者BreakCountを1減らす。
- BreakCountは0未満にせず、0到達時のBreakを一度だけ開始する。
- HP 0は行動/QTE/連撃より優先して終局させる必要がある（変更仕様02記載のKO要件を設計に反映）。

### 2.3 利用者回答を反映した確定方針と残件

- プレイヤーTauntは自身のTechniqueGaugeを上げると同時に、敵の攻撃意欲も上げる。上昇量・持続・難易度差は未設定。
- 敵はプレイヤーと共通のTechniqueGaugeを使い、Techniqueを実行する。敵にはQTEを出さず、モーションごとの成功確率で成否を判断する。
- HardまではCounterを通常候補にも含め、Master / Transcendentは反応専用。
- CounterはTechnique初撃だけ成立機会を持つ。初撃をCounterしなかった場合、2〜5撃目を見てから後追いCounterを開始することはできない。
- Counter反撃5連撃は各段固定1ダメージ、最大5段とする。値は`CombatActionResolver.TechniqueCounterRetaliationDamage`定数で一元管理する。反撃連撃中はCounter不可。
- 通常5連撃の倍率粒度、Techniqueの費用とゲージリセット、Restのゲージ影響は変更仕様02で未決。現行Runtimeの動作を維持し、新規に再定義しない。
- BreakCount初期値はSelf/Opponent assetを3にそろえ、0到達後の重複Break通知を抑止。スタミナ0時Breakの詳細とBreak復帰後スタミナは別途未確定。
- 敵Techniqueのモーション成功率初期値はEasy〜Transcendentで0.92 / 0.95 / 0.97 / 0.985 / 0.995。4モーションを独立して順に判定し、最初の失敗で残りを中止する。

## 3. 提案ディレクトリ構成

実際のUnityソースルートは `Assets/Scripts/Features/` です（添付書面の `Scripts/Features/` はAssets以下を指す表記として解釈）。

```text
Assets/Scripts/Features/
├── Combat/                              # 既存。共有戦闘モデルと解決
│   ├── BattleSession.cs                    # BattleSession
│   ├── CombatantContext.cs
│   ├── CombatStateMachine.cs
│   ├── CombatActionResolver.cs
│   ├── State/
│   ├── Presentation/
│   └── View/
└── EnemyAI/
    ├── Core/                            # Unity非依存の判断モデル / EnemyAI.Core.asmdef
    │   └── OpponentAI.cs               # Core値型/判断器/PatternTracker/乱数/Technique判定
    ├── Data/                            # Unity assetとCore設定の変換 / EnemyAI.Data.asmdef
    │   └── EnemyAIDifficultySO.cs         # EnemyAIDifficultySO / 選択中Difficulty
    └── Presentation/                    # AI service / EnemyAI.Presentation.asmdef
        └── OpponentAIService.cs         # Coreサービスの薄いadapter

# 既存 BattleSceneBridge（Assembly-CSharp）がCombatとのadapterを担当
```

### asmdef境界（採用案）

```text
EnemyAI/Core/EnemyAI.Core.asmdef                 # Unity参照なし
EnemyAI/Data/EnemyAI.Data.asmdef                 # UnityEngine、EnemyAI.Core参照
EnemyAI/Presentation/EnemyAI.Presentation.asmdef # UnityEngine、EnemyAI.Core、EnemyAI.Data参照
Assembly-CSharp                                  # 既存BattleSceneBridgeがCombat接続adapter
```

この3つのasmdefは追加済みです。依存は一方向で、CoreはUnity/Combatを参照せず、DataはCoreとUnityEngine、PresentationはCore/Dataだけを参照します。既存 `BattleSceneBridge` はAssembly-CSharpのままAIとCombat双方を参照し、Combat型とSnapshot/Intentの変換を担当します。既存Combat全体の移動やRuntime assembly化は今回の設計・導入に含めません。

## 4. クラス責務・境界

| クラス/型 | 層 | 責務 | 依存してよい対象 |
|---|---|---|---|
| `IOpponentAI` | Core | 将来分割する場合の初期化・観測更新・判断・リセット契約（現行は未作成） | Coreの値型/インターフェースのみ |
| `OpponentObservation` | Core | AIが判断に使える読み取り専用スナップショット（双方の状態、HP/スタミナ割合、Technique状態、直近イベント、行動可能性） | Unity型なし |
| `OpponentActionIntent` | Core | Attack/Counter/Rest/Taunt/Techniqueの要求と優先理由を表現 | Unity型なし |
| `OpponentDecisionEngine` | Core | 適格候補の生成、優先度/重み選択、予約行動の排他制御 | `DifficultyRules`、乱数ポート |
| `PlayerPatternTracker` | Core | Master以上の反復入力を有限窓・閾値で記録 | 入力イベント値のみ。ViewやButton参照なし |
| `EnemyTechniqueSequence` | Core | 各Motion後の成功率を一段ずつ抽選し、最初の失敗で後続を止める | `IRandomSource`、モーション成功率。Combat/QTE UI依存なし |
| `IRandomSource` | Core | 乱数を注入し、再現可能な決定を可能にする | Unity Randomを直接呼ばない |
| `EnemyAIDifficultySO` | Data | Inspector設定（候補重み、反応率、待機/予兆、反復閾値、各種倍率、4モーションそれぞれのTechnique成功率） | UnityEngine、シリアライズ可能な設定値 |
| `EnemyAIProfileSO` | Data | 個体差を追加する場合の拡張案（現行は未作成） | Data→Coreのみ |
| `OpponentAIService` | Presentation | Core engineと設定を組み立て、Snapshotを受けてIntentを返す。Unity assetをCore設定に変換 | Core、Data |
| `BattleSceneBridge`内のAI adapter | 既存Assembly-CSharp | StateChanged、DamageTaken、Technique、Taunt、Break等を観測値へ変換し、Intentを`BattleSession.RequestAction(Opponent, ...)`へ渡す。Bind/Unbindを所有 | Core/Data/Presentation asmdef、既存Combat |
| `BattleSession` | 既存Combat | Self/Opponent状態、共有行動要求、解決器、1試合の更新所有 | AI判断を保持せず、現状のBattleSceneBridgeから共通要求を受ける |
| `CombatActionResolver` / `CombatResolver` | 既存Combat | 攻撃・Counter・Technique段ごとの一意な解決、Break/HP処理 | AI難易度重みを参照しない |
| `BattleSceneBridge` | 既存Presentation | Scene参照、プレイヤー入力、QTE、双方ViewとSessionを結線 | Coreの判断詳細を持たない |

Coreが`CombatantContext`を直接参照するとUnity依存の既存Combatコードを純粋C#層へ引き込むため、CoreはスナップショットとActionIntentだけを扱います。Presentation AdapterがContext/SessionとCoreの境界をつなぎます。これによりプレイヤーと同じデータ/実行ルールを使いながら、AIロジックは単体テスト可能になります。

### 契約の形（設計例）

```csharp
public interface IOpponentAI
{
    void Reset();
    void Observe(in OpponentObservation observation, float deltaTime);
    bool TryDecide(in OpponentObservation observation, out OpponentActionIntent intent);
}
```

`TryDecide`は命令を直接実行せず、Intentを返します。Assembly-CSharp側のBridge adapterは一度だけ共通RequestActionへ送ります。拒否時に費用を減らしたり、同じTickで別Actionを連打したりしません。実際の型名は既存C#規約に沿って実装時に固定します。

## 5. AI状態と決定フロー

### 5.1 状態モデル

AIの思考状態と戦闘アクション状態を分離します。攻撃中/Break中など戦闘状態は`CombatantContext.CurrentState`を唯一の正として、AIに重複保持しません。

```text
Disabled ──Battle start──> Observe
Observe ──KO/Match ended──> Stopped
Observe ──Opponent Break/Busy──> Observe (no intent)
Observe ──player Technique setup──> PunishPending
PunishPending ──Opponent can act──> Attack intent ──accepted──> Observe
Observe ──reaction rule matches──> CounterPending ──accepted──> Observe
Observe ──no immediate response──> ChooseCandidate
ChooseCandidate ──candidate selected──> SubmitIntent
SubmitIntent ──accepted──> Observe
SubmitIntent ──rejected──> RetryAfterDecisionDelay
```

CounterPendingは現在行動/Breakを破って即実行する状態ではありません。予約は一つだけ。通常AttackやTechniqueなど既に受理済みの行動が優先され、競合時は仕様化した優先順位で一方を破棄します。

### 5.2 1回の判断パス

1. Match終局/KOを確認し、該当すれば即Stopped。保留Intentとパターン履歴を破棄する。
2. Opponent状態がBreakOut、Hit、Rest、Technique、Counterなど行動受付不可なら新規開始をしない。共通戦闘受付が最終拒否権を持つ。
3. 新しい観測イベントを取り込む。プレイヤーのAttack開始、Counter開始、Taunt開始、Technique開始/終了、被弾などをイベントIDで重複排除する。
4. 仕様で優先される状況（プレイヤーTechniqueの印/QTE中など）があれば、その優先Intentを適格性チェックへ送る。
5. それ以外は状態・リソース・難易度条件で候補を作る。資源不足Actionや実行不能Actionは抽選前に外す。
6. 候補が空なら次回判断時刻を設定し待機する。RestはHP/スタミナ条件に応じた通常候補または必須候補とする。
7. Intentを一度だけ共通Action要求へ送り、受理された時だけ内部予約を消す。拒否時は次の判断時刻まで待つ。

### 5.3 行動別ルール案

| 状況 | 設計ルール | 確度 |
|---|---|---|
| 通常戦闘 | 難易度ルールで適格なAttack/Rest/Counter候補を作り、重み抽選 | 提案 |
| プレイヤーTaunt | Taunt開始/完了を一度だけ観測し、敵のAttack意欲を上げる。意欲上昇はAttackの重みに反映する案 | 方針確定、量/持続/難易度補正は調整 |
| プレイヤーの印/QTE中 | Techniqueを中断させず、敵が既に行動中なら次の行動判断でAttackを優先 | 変更仕様02＋提案（開始タイミングは要確認） |
| プレイヤーの5連撃 | 1〜5段目を共通Resolverが解決。初撃のみCounter受付。初撃Counter成立なら通常連撃を即中止し反撃連撃へ分岐 | 合意仕様 |
| 敵Counter | Hardまでは通常候補にも入れる、Master以上は反応専用。反応入口と通常入口は同一Counter要求へ集約 | 方針確定 |
| 敵Break | `CurrentState == BreakOut`中はAI要求禁止。終了イベント後、共通復帰ルールに従って観測へ戻る | 合意ルール/共通処理実装待ち |
| 敵Rest | 適格候補としてのみ開始。Rest被弾中断と回復量は共通Combatルールを使う | 提案。中断の共通仕様要確認 |
| 敵Technique | 共通Gaugeを使い、QTEや追加の専用予兆/成功条件なしで4モーションをPlayerと同じMotion indexで再生。各モーション後に確率判定し、最初の失敗で中止 | 方針確定。難易度別成功率を設定、Motion対応を追加 |

### 5.4 敵Techniqueのモーション判定

敵がTechnique Intentを出して共通 `RequestAction(Technique)` が受理された後、BridgeはMotion index 0〜3を順に`Technique.PlayMotion`へ送り、既存のCombatantViewがAnimatorの`Motion` intへ反映します。Enemy Controllerは各indexを対応する専用AnimationClipへ接続します。特にMotion=3は`Enemy_Technique_Motion_3` state/clipを再生し、`Enemy_FingerStrike_Standby`を流用しません。各Enemy clipの約0.333〜0.35秒の表示後に、AI Coreの `EnemyTechniqueSequence.RollMotion`でその段の成功率を抽選します。最初の失敗で残りを再生せず、既存Technique失敗経路へ進みます。4つ成功なら既存Technique成功/5連撃経路へ進みます。敵QTEや追加成功条件は設けません。

| Motion int | Enemy Animator state | AnimationClip |
| ---: | --- | --- |
| 0 | `Enemy_Technique_Motion_0` | `Enemy_Technique_Motion_0.anim` |
| 1 | `Enemy_Technique_Motion_1` | `Enemy_Technique_Motion_1.anim` |
| 2 | `Enemy_Technique_Motion_2` | `Enemy_Technique_Motion_2.anim` |
| 3 | `Enemy_Technique_Motion_3` | `Enemy_Technique_Motion_3.anim` |

```text
Technique accepted
  → motion 1 probability roll
  → motion 2 probability roll, only if motion 1 succeeded
  → motion 3 probability roll, only if motion 2 succeeded
  → motion 4 probability roll, only if motion 3 succeeded
      ├─ any motion fails → Opponent.Technique.Fail() → shared TechniqueFail / BreakCount path
      └─ all four succeed → Opponent.Technique.Success() → shared TechniqueSuccess / 5-hit path
```

4モーションそれぞれにProfileから成功率を与えます。各アニメーション後の判定は独立した乱数抽選とし、失敗時点で残りを再生/抽選しません。敵用の成功/失敗は既存 `Technique.Success()` / `Fail()` をBridge adapterから呼び、`BattleSession` が接続しているTechnique成功/失敗経路へ渡します。これにより失敗時BreakCount減少・成功時の連撃処理を二重実装しません。ゲージの成功/失敗後処理はプレイヤーと同じ未決ルールを共有します。

### 5.5 TechniqueとCounterの一意な解決

連撃は一つの`ActionSequenceId`を持つ。Resolverは以下を満たす必要があります。

```text
Technique sequence start
  ├─ hitIndex 0前にtargetがCounterを実行し、初撃判定時にもCounter有効
  │    ├─ Technique初撃ダメージを適用しない
  │    ├─ 発動者BreakCountを1だけ減らす
  │    ├─ CounterTechnique反撃シーケンスを開始（各段固定1ダメージ、最大5段）
  │    ├─ 反撃5連撃中のCounter要求を拒否
  │    └─ 元Techniqueの残り4段を中止
  └─ Counter不成立
       ├─ 通常Technique段を一度適用（防御側BreakCountは減らさない）
       └─ 2〜5段を継続。ただしKO/終局なら残り段を中止
```

Counterはプレイヤーが`CurrentState == None`で、スタミナが足り、Counter反撃中でなければ、敵Techniqueの進行フェーズに関係なく要求できます。Counter状態は通常0.3秒で終了し、Technique成功演出0.5秒後の初撃解決時にプレイヤーがCounter状態なら成立します。早く押して状態が切れた場合は失敗し、通常初撃を受けます。初撃解決後は通常連撃へ移り、そこで後追いCounterは成立しません。反撃5連撃中はCounter不可とし、各段固定1ダメージ、最大5段です。各段のDamageTextはTechnique連撃と同じくランダム位置に表示します。

被弾を受けてもQTE状態を継続する処理と、HP 0時QTEを終了させる処理は別イベントとして扱います。`DamageTaken`だけでTechniqueをCancelせず、`HealthChanged(0)`/MatchEndedで終局ガードを発火します。遅延Coroutine/AnimationEventはSequenceIdとMatchEndedで無効化します。

## 6. 難易度・個体パラメータ

AI判断値を`CombatantData`の戦闘能力値へ混ぜず、次の責務で分割します。

### 共有Combatデータ

- HP / Power / Stamina / BreakCount / TechniqueGauge / Rest回復など、両者が持つ戦闘状態と値。
- 行動Cost、攻撃段の解決、Counter有効時間、Break、KOの共通規則。
- 行動開始はSelf/Opponent共通で`CurrentState == None`に限定する。既存FingerStrikeの`active=false`による命中解決は開始ではなく終了処理として許可する。敵AIが攻撃中に反応Counterを要求しても拒否し、予約攻撃を取り消さない。
- FingerStrike中の通常被弾はダメージのみ適用し、攻撃状態・予約予兆を維持する。Counter等の専用反撃成立時はHit/Breakへ遷移して中断する。Self/Opponentで共通適用し、維持中はHit演出で攻撃予兆を隠さない。
- TechniqueSuccess演出中の被弾はHPダメージを適用するが、Hit状態/Hit AnimationでSuccess演出を上書きしない。CounterによりBreakが成立した場合はBreakOutを優先する。
- FingerStrike自身のDamageはImpact後に一度だけ適用する。Startup開始、QTE開始、TimingDecidedだけで命中扱いにしない。ImpactをDamage commit pointとしてPlayer/Opponent共通化する。
- PlayerのTimingGradeは攻撃単位で保持する。Bad=1、Perfect=Powerの間を3等分し、Good/Greatの通常命中ダメージを求める。敵はQTEなしのためPowerを使用する。Counter成立時は通常命中ダメージを適用しない。
- 行動中のPlayerコマンドはUIとBattleSessionの双方で不可にし、入力Bufferを作らない。スタミナ変更イベントで行動ロックを解除しない。
- 実装では`FingerStrike`が開始/Impact要求/Impact一回確定/Animation完了を保持し、`CombatantContext.CurrentState`を完了までFingerStrikeに保つ。敵の予兆timerとPlayer QTEはImpact要求までを担当し、AnimationEvent relayがCombatantViewからmodelへImpact/完了を返す。Counter/Break等の状態遷移は未完了SequenceをCancelする。FingerStrike Animator BoolはCombatantViewのFingerStrike event購読だけが書き、Impact専用Triggerも同Viewが書く。Unity Editor/Play Mode接続確認は未実施。設計・実装対応表は[08 戦闘行動フェーズ・Animation状態管理設計](./08_戦闘行動フェーズ・Animation状態管理設計.md)を参照。
- 敵だけの倍率はDifficulty/Profileから共通値に適用し、Resolverには最終値を渡す。

### 敵AI専用ルール

- 行動候補の有効/無効、Attack/Rest等の重み、待機時間。
- Reactive Counter率、反応遅延、対象Action種類。
- PlayerがFingerStrikeを開始した時点で反応抽選し、成功した反応は難易度別範囲から遅延時間を引く。QTE確定前に遅延が満了した時だけCounter開始を要求し、確定時に未発動なら破棄する。Enemyが`None`以外なら予約しない。反復検知による発動保証は残るが、開始タイミングは遅延抽選の影響を受ける。
- Master以上の反復入力窓・回数・再反応クールダウン。
- 複合Attackの条件・抽選率。
- `MaxStaminaMultiplier`、各ActionCostMultiplier、Rest中スタミナ回復`RestMultiplier`、敵専用Rest中HP回復`RestHealthMultiplier`（04記載の難易度倍率方式）。HP回復とスタミナ回復は別々に調整する。
- `TauntThreatRule`はTaunt開始を受け、敵Attack意欲の加算と減衰を管理する。数値と持続時間は調整データとする。
- 敵Techniqueは通常候補に含めるかを難易度Profileで設定し、受理後は追加の敵専用発動条件や予兆を置かない。AIは4モーションそれぞれの成功率を順に判定し、最初の失敗なら既存Technique失敗経路（BreakCount減少を含む）へ通知する。4つ成功なら既存成功/5連撃経路へ通知する。確率は難易度/個体Profileから取得する。

`EnemyAIDifficultySO`はInspector/Unity専用の保存形式、`DifficultyRules`はUnity型に依存しない値として分けています。SO値を開始時にClampし、試合中にアセットを直接変更しません。敵個体差SOは現行未作成で、必要になった際は難易度倍率に個性差（例：Counter得意、連撃型）を重ね、候補条件を一層に限定します。

## 7. イベント・Tick接続

推奨更新系列は以下です。

```text
BattleSceneBridge.Update(deltaTime)
  → BattleSession.Tick(deltaTime)              # Self/Opponent Context更新
  → OpponentAIService.Tick(deltaTime)           # 反復入力履歴の時間窓
  → Snapshotを作成してOpponentAIService.Decide
  → IntentをBattleSession.RequestAction(Opponent, ...)
  → 共通CombatResolver
  → Context event (StateChanged / DamageTaken / HealthChanged / Break / Technique)
  → Bridge callbacks / View / Player QTE

プレイヤー指撃への反応Counterは、Player FingerStrike開始イベントで反応可否を抽選し、成功した場合に難易度別ランダム遅延を予約します。遅延満了後、Playerの指撃QTE結果が確定する前ならCounter要求を出します。QTE結果確定時点で未発動の予約は破棄します。これにより反応開始は攻撃ごとに変わり、Counter有効時間0.3秒とプレイヤーのQTE停止時刻の重なりで成立が決まります。敵が別行動中は予約せず、別行動への割り込みも共通RequestActionで拒否します。Technique初撃は成功演出の待機後に別途解決します。
```

実装上の制約:

- Opponent AIをUnity `Update()`で別にTickしない。既存 `BattleSceneBridge.Update()` のSession更新後に一度だけ評価し、二重Tick・フレーム順の揺れを防ぐ。
- `BattleSession.Tick`のキー入力デバッグ分岐は本番挙動から除く。
- Combatイベント購読は既存Bridgeの `EventSubscriptionScope` にBind時登録し、OnDisable/Dispose時に解除する。試合再生成で旧Sessionの購読が残らないようにする。
- 通常のIntent判定はSession更新後に一度だけ行う。プレイヤーFingerStrike開始時に予約した反応Counterは、Bridge.Updateで遅延を進め、QTE結果確定前だけ一度要求する。
- AI乱数seedを試合開始時に注入し、バグ再現可能なログにseed/intent/rejection reasonを含める。
- UI/Animator参照や`GameObject`をCoreに渡さない。

## 8. 競合・異常系ガード

| 事象 | ガード |
|---|---|
| Break中のAI要求 | Adapter前チェック＋共通RequestAction拒否。拒否ではCost消費なし |
| KO/MatchEnded | Session終局フラグを先に立て、以後のRequestAction、AI Tick、回復、連撃段、遅延イベントを拒否 |
| 同時攻撃/Counter競合 | 1つの決定済み解決順を設け、段IDとActionSequenceIdで一回だけ適用 |
| Double Break | `BreakCountDown`は0未満にしない。すでにBreak中なら再通知しない。Break開始イベントは0への遷移時のみ |
| AIと手動Debugの併走 | debug inputをBuild構成/明示フラグで隔離。通常BuildではAIのみ |
| RequestAction拒否 | intent破棄または遅延再試行。スタミナ不変、同フレーム再要求禁止 |
| QTE中被弾 | Damageを適用してもQTEは維持。Break減少を呼ばない。HP 0は別の終局経路 |
| AnimationEvent遅延/二重 | `ActionSequenceId + hitIndex`を一回処理テーブルで保護。終局・中断後は無効 |
| Event購読残り | `EventSubscriptionScope`相当をSession lifecycle単位でDispose |
| 無効設定 | SO読込時に重み/確率/時間/倍率の範囲検査。候補0件ならWait/Rest安全遷移 |

## 9. 実装優先順位

### Phase 0: 共通Combat整合

- `RequestAction`の全状態受理判定とスタミナ費用を一元化。
- HP 0/MatchEndedガードをSessionとResolverに導入。
- BreakCount=0遷移の一回性、BreakCount初期値3との設定差を解消。
- Attack/TechniqueのSequenceId、段ごとの二重解決防止を設計。
- 初撃Counter反撃とその反撃量を確定・実装。

### Phase 1: AI MVP

- Core decision engine、観測snapshot、Intent、乱数注入。
- Easy〜NormalのAttack/Rest候補と予兆を接続。
- Hardの通常Counter候補、およびMaster以上の反応Counterを設定どおり有効化。
- Technique中の攻撃誘発を優先処理として実装。
- プレイヤーTaunt時の敵Attack意欲上昇を接続。
- 敵TechniqueをQTEなしで実行し、モーションごとの成功確率で分岐。
- Counter成立はTechniqueの初撃判定時だけとし、初撃未Counter後は受付を閉じる。
- Bridge lifecycle、debug input除去、Session単一Tick。

### Phase 2: 上位難易度・データ差替

- PlayerPatternTracker、Master反復適応。
- Transcendentの二段攻撃と防御Window。
- SOで難易度と敵タイプを差し替え、コスト/回復倍率を適用。
- Taunt意欲上昇・Techniqueモーション成功率をプレイテストで調整。

### Phase 3: asmdef境界を適用

- EnemyAI.Core / Data / Presentationのasmdefを作成し、Presentation asmdefからCombat型への依存を作らない。
- 既存BattleSceneBridge（Assembly-CSharp）をObservation/Intent adapterとして使う。
- 既存Combat全体のRuntime asmdef移行は含めない。導入後はAssembly-CSharpからAI asmdefへの参照、Scene/Prefab参照を検証。

## 10. 単体テスト・検証観点

CoreはUnityEngineなしでテストします（テストコードは別途テストAssemblyで実施）。

- 乱数seed固定時の候補選択再現、重み0/候補0/確率境界。
- Break/KO/Busy時にIntentを作らない。
- Cost不足Actionが候補外となり、拒否時に再入連打しない。
- Taunt/Attack/Techniqueイベント重複配送を一度だけ記録。
- 敵TechniqueのMotion 0〜3が対応するAnimator stateへ順番に遷移すること、各約0.35秒後の成功率境界（0/1）、最初の失敗で残りMotionを再生しないこと、4連続成功時だけ既存5連撃成功経路へ進むことを確認。
- 敵Technique成功/失敗でQTE UIを起動しないこと。失敗時のBreakCount減少は共通Technique失敗経路で一度だけ発生。
- プレイヤーTaunt開始イベント一回でThreatを一度だけ加算し、連続Tickで加算し続けない。
- Technique中被弾はPunishPendingとなり、行動可能時にAttackを優先、QTE中断/Break減少をAIから要求しない。
- 初撃Counterなら5段目までの通常ダメージなし、発動者BreakCount -1一回、反撃5段だけ一度。2段目以後のCounterは起こらない。
- 通常Technique命中で防御側BreakCount不変。
- HP 0/MatchEnded後に連撃残段・Rest回復・予約反応が実行されない。
- PatternTrackerが窓外入力を捨て、Master条件成立時だけ反応候補を作る。
- Reset後に前試合の予約Action/履歴/イベントが残らない。

Unity統合検証ではBridge Bind/Unbind、Opponent View、Debug入力併走、QTE UI、AnimationEvent欠落/二重、Scene再入場、実際の難易度SO参照、全試合終局を確認します。テスト/Play Modeは本書作成時点では実行していません。

## 11. 実装進捗と残る確認事項・調整値

### 実装済み（未プレイテスト）

- EnemyAI Core/Data/Presentationのasmdef境界、難易度選択値、難易度別ルール初期値を追加。
- Titleの難易度ボタンからBattleSceneへ難易度を渡し、BattleSceneBridgeでOpponent AIをSession更新後に一度だけ評価。
- OpponentのAttack予兆、Taunt threat、Techniqueの4回逐次成功率判定、Hard通常Counter、Master以上反復Counter、Transcendent二段攻撃を接続。
- Technique初撃だけCounter判定し、初撃後のCounter要求とCounter反撃中のCounterを拒否。反撃各段は固定1ダメージ、最大5段。
- BreakCount=3、重複Break防止、KO後のSession更新/行動要求/Technique連撃停止を追加。
- 最大スタミナ・Rest中スタミナ回復・Rest中HP回復・行動コストの難易度倍率を各ScriptableObjectからBattleSession/CombatantContextへ適用。HP回復はスタミナ回復から分離し、敵専用`RestHealthMultiplier`で設定する。初期倍率はEasy〜Transcendentで0.10 / 0.125 / 0.15 / 0.175 / 0.20（標準HP回復率0.1/秒に対して1.0%〜2.0%/秒）。

Unity Editorでのコンパイル、Scene実行、Play Mode確認は未実施。

1. **未決の共通Technique値：** 通常5連撃倍率の粒度、発動時コスト/中断時返還、TechniqueGaugeの発動後リセット/Rest影響。
2. **バランス調整：** Tauntによる敵Attack意欲上昇量/持続/難易度差、スタミナ倍率、目標勝率/試合時間。
