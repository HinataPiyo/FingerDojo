# 05 敵NPCロジック詳細設計

## 1. 文書の位置づけ

本書は敵NPC AIの実装前詳細設計です。コードに存在する事実、変更仕様02で合意されたルール、本書で提案する構造、利用者確認待ちの事項を区別します。本書の追加だけではAIや戦闘処理は実装されません。

### 仕様の優先順位

1. Techniqueの合意ルールは `Docs/仕様書/FingerDojo_変更仕様_02.txt` を正とする。
2. 現行コードは実行基盤の実態を示すが、合意ルールに沿っているとは限らない。コード上の差は「現行差分」として記録し、旧動作を合意仕様に読み替えない。
3. 敵AIの難易度と行動選択は [04 敵設計](./04_敵設計.md) の方針に従う。確認前の提案は本書では仮置きとする。

## 2. 整合性確認結果

### 2.1 確認した実行基盤

| 対象 | 現行確認 | 設計への影響 |
|---|---|---|
| 戦闘Session | `BattleRoot.cs` 内の `BattleSession` が Self/Opponent の `CombatantContext`、行動要求、Tick、`CombatActionResolver` を所有 | 添付指示にある `BattleRoot` はクラス名ではない。接続先は `BattleSession` |
| Scene接続 | `BattleSceneBridge.Awake()` がSession生成、`OnEnable()` が入力・QTE・ViewをBindし、`Update()` からSession.Tickを呼ぶ | AIを別MonoBehaviourの独立Updateで動かさず、Sessionの更新系列に一つだけ接続する |
| Opponent入力 | `BattleSession.Tick` にSpace/B/VキーでOpponentへCounter/FingerStrikeを送るデバッグ処理がある | AI接続前に撤去または開発専用ガードへ隔離しないと、AIと二重行動する |
| Opponent View | BridgeはOpponent ViewをBindするが、Technique QTEイベントはSelfのみをQTE UIへ接続する | NPC TechniqueはプレイヤーQTE UIをそのまま使えない。NPC側QTEの扱いを決める必要がある |
| 行動要求 | `RequestAction` はスタミナ費用の一部を確認するが、全状態の許可条件を共通化していない。Restは遷移結果を検査せず受理扱い | AI適格性チェックだけでは不十分。最終可否は共通戦闘ルール側で堅牢化する |
| 状態遷移 | `CombatStateMachine.TryTransitionTo` はBreakOut→Hitを拒否する以外、遷移先を広く許可する | Break/Hit/Technique中の割り込み条件を明示する必要がある |
| Technique中の被弾 | `CombatantContext.OnStateChanged` のTechnique.Cancel呼出しは現在コメントアウトされ、「一旦、攻撃を受けても中断しない」と記載 | 変更仕様02の「通常被弾ではTechniqueを継続」と方向は合う。ただしHP 0時停止やBreakCount非減少、QTE継続の全体保証は未確認 |
| Techniqueダメージ | `BattleSession` はSelf/Opponent双方のTechniqueApplyDamageを連撃Resolverへ結線。現行 `CombatResolver` は各段を通常適用し、Counter状態を検査しない | 初撃Counter分岐、反撃連撃、KO後停止をResolver側の一意な連撃処理として追加設計する |
| BreakCount | `Break` はデータ値を初期値とし、0以下で毎回Break通知を発行しうる。Opponent assetの初期値は2 | 変更仕様02の初期値3と異なる。二重Break通知を防ぐガードと合意値への調整が必要 |
| Taunt/ゲージ | `CombatantContext.Tick` はTaunt状態中にTechnique倍率を時間比例上昇。Opponentの初期倍率は0.25、上限1.25、Taunt1秒、増加量0.25 | 敵も共有Techniqueモデルを持つ値設定だが、AIがTaunt/Techniqueを選ぶルールは未実装 |
| Assembly定義 | `Assets` 内に `.asmdef` は見つからず、Scene YAMLの識別子は `Assembly-CSharp` | 現在Core/Presentationのアセンブリ分離はない。アセンブリ境界を作るなら別工程でCombatコードの依存を整理する |

### 2.2 仕様02との照合

次を敵AIと共通戦闘解決で満たすことを要件とします。

- Techniqueはブレイク条件なしで開始可能。TechniqueGaugeは0.25〜1.25、Tauntの1回の完了で+0.25。開始時ゲージ値を倍率に用いる。
- 印/QTE中に被弾しても技を中断せず、被ダメージを適用し、BreakCountを減らさない。相手は攻撃を仕掛ける。攻撃可能状態でない敵は、次の判断機会に攻撃を優先する案とする。
- Technique QTE失敗/時間切れは即終了し、発動者BreakCountを1減らす。
- 5連撃通常命中では防御側BreakCountを減らさない。
- 5連撃初撃をCounterされたらTechnique側ダメージを無効化し、発動者が軽減反撃の5連撃を受け、発動者BreakCountを1減らす。
- BreakCountは0未満にせず、0到達時のBreakを一度だけ開始する。
- HP 0は行動/QTE/連撃より優先して終局させる必要がある（変更仕様02記載のKO要件を設計に反映）。

### 2.3 未確定・衝突している事項

- 添付指示は「プレイヤーが煽ると敵が攻撃誘発」と書く。一方、変更仕様02ではTauntは自分のTechniqueGaugeを上げる行動であり、相手の行動誘発効果は定義されていない。
- 敵側TechniqueGaugeの共有方針は添付指示が設計対象に挙げるが、敵AIがTechniqueを実際に使うか、使用時に人間同様のQTEを要求するかは合意されていない。
- 04のCounter範囲は「Hardまで通常候補」「Hard以降は反応専用」でHardが重複する。暫定案はHardまで通常候補、Master以上は反応専用。
- Counter反撃5連撃の軽減率・元ダメージ基準、通常5連撃の倍率を1段ごとに使うか合計に使うか、Techniqueの費用とゲージリセット、Restのゲージ影響は変更仕様02で未決。
- BreakCount合意初期値3に対しOpponent assetは2。スタミナ0時Breakの詳細とBreak復帰後スタミナも別途未確定。

## 3. 提案ディレクトリ構成

実際のUnityソースルートは `Assets/Scripts/Features/` です（添付書面の `Scripts/Features/` はAssets以下を指す表記として解釈）。

```text
Assets/Scripts/Features/
├── Combat/                              # 既存。共有戦闘モデルと解決
│   ├── BattleRoot.cs                    # BattleSession
│   ├── CombatantContext.cs
│   ├── CombatStateMachine.cs
│   ├── CombatActionResolver.cs
│   ├── State/
│   ├── Presentation/
│   └── View/
└── EnemyAI/
    ├── Core/                            # Unity非依存の判断モデル
    │   ├── IOpponentAI.cs
    │   ├── OpponentObservation.cs
    │   ├── OpponentActionIntent.cs
    │   ├── OpponentDecisionEngine.cs
    │   ├── CandidateAction.cs
    │   ├── DifficultyRules.cs
    │   ├── PlayerPatternTracker.cs
    │   └── IRandomSource.cs
    ├── Data/                            # Unity assetとCore設定の変換
    │   ├── EnemyAIDifficultySO.cs
    │   └── EnemyAIProfileSO.cs
    └── Presentation/                    # Unity/GameSession/Event adapter
        ├── OpponentAIBridge.cs
        ├── OpponentCombatAdapter.cs
        └── OpponentEventRelay.cs
```

### asmdef境界案

```text
EnemyAI/Core/EnemyAI.Core.asmdef                 # Unity参照なし
EnemyAI/Data/EnemyAI.Data.asmdef                 # UnityEngine、EnemyAI.Core参照
EnemyAI/Presentation/EnemyAI.Presentation.asmdef # UnityEngine、EnemyAI.Core、Combat Runtime参照
Combat/Combat.Runtime.asmdef                     # 既存CombatモデルをRuntime asmdefへ移す場合
```

これは将来構成案であり、現在存在するasmdefではありません。Unityではasmdefからpredefined `Assembly-CSharp` を参照できないため、Presentation asmdefだけ追加しても既存Combat型には接続できません。まずCombat Runtimeをasmdef化できる依存に整理するか、初期導入では名前空間による論理境界を先行し、asmdef移行を別作業に分けます。現行 `CombatantContext.cs` の `UnityEditor.Build` usingなどEditor参照もRuntime asmdef導入前に除去/分離が必要です。

## 4. クラス責務・境界

| クラス/型 | 層 | 責務 | 依存してよい対象 |
|---|---|---|---|
| `IOpponentAI` | Core | 初期化・観測更新・判断・リセットの契約 | Coreの値型/インターフェースのみ |
| `OpponentObservation` | Core | AIが判断に使える読み取り専用スナップショット（双方の状態、HP/スタミナ割合、Technique状態、直近イベント、行動可能性） | Unity型なし |
| `OpponentActionIntent` | Core | Attack/Counter/Rest/Taunt/Techniqueの要求と優先理由を表現 | Unity型なし |
| `OpponentDecisionEngine` | Core | 適格候補の生成、優先度/重み選択、予約行動の排他制御 | `DifficultyRules`、乱数ポート |
| `PlayerPatternTracker` | Core | Master以上の反復入力を有限窓・閾値で記録 | 入力イベント値のみ。ViewやButton参照なし |
| `IRandomSource` | Core | 乱数を注入し、再現可能な決定を可能にする | Unity Randomを直接呼ばない |
| `EnemyAIDifficultySO` | Data | Inspector設定（候補重み、反応率、待機/予兆、反復閾値、各種倍率） | UnityEngine、シリアライズ可能な設定値 |
| `EnemyAIProfileSO` | Data | 難易度共通ルールと敵個体差を組み合わせ、Core用設定へ変換 | Data→Coreのみ |
| `OpponentCombatAdapter` | Presentation | `CombatantContext`等からObservationを作る。Intentを`BattleSession.RequestAction(Opponent, ...)`へ変換 | Core、Combat Runtime |
| `OpponentEventRelay` | Presentation | StateChanged、DamageTaken、TechniqueStarted/Ended、Taunt完了、行動解決結果を購読し、AI用イベントへ変換 | Core契約、Combat Runtime |
| `OpponentAIBridge` | Presentation | AIのライフサイクルをBattleSession/BridgeのTickへ接続し、Bind/Unbind/Disposeを所有 | Core、Data、Combat Runtime |
| `BattleSession` | 既存Combat | Self/Opponent状態、共有行動要求、解決器、1試合の更新所有 | 将来 `IOpponentAI` の注入口を持つ。AI判断ロジック自体を含めない |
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

`TryDecide`は命令を直接実行せず、Intentを返します。Adapterは一度だけ共通RequestActionへ送ります。拒否時に費用を減らしたり、同じTickで別Actionを連打したりしません。実際の型名は既存C#規約とasmdef移行方針を確定してから固定します。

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
3. 新しい観測イベントを取り込む。プレイヤーのAttack開始、Counter開始、Taunt完了、Technique開始/終了、被弾などをイベントIDで重複排除する。
4. 仕様で優先される状況（プレイヤーTechniqueの印/QTE中など）があれば、その優先Intentを適格性チェックへ送る。
5. それ以外は状態・リソース・難易度条件で候補を作る。資源不足Actionや実行不能Actionは抽選前に外す。
6. 候補が空なら次回判断時刻を設定し待機する。RestはHP/スタミナ条件に応じた通常候補または必須候補とする。
7. Intentを一度だけ共通Action要求へ送り、受理された時だけ内部予約を消す。拒否時は次の判断時刻まで待つ。

### 5.3 行動別ルール案

| 状況 | 設計ルール | 確度 |
|---|---|---|
| 通常戦闘 | 難易度ルールで適格なAttack/Rest/Counter候補を作り、重み抽選 | 提案 |
| プレイヤーTaunt | Taunt完了イベントを一度記録。敵Attack誘発は仕様02未定義のため、確認が取れるまで通常候補の一部として扱わない | 要確認 |
| プレイヤーの印/QTE中 | Techniqueを中断させず、敵が既に行動中なら次の行動判断でAttackを優先 | 変更仕様02＋提案（開始タイミングは要確認） |
| プレイヤーの5連撃 | 1〜5段目を共通Resolverが解決。初撃のみCounter受付。初撃Counter成立なら通常連撃を即中止し反撃連撃へ分岐 | 合意仕様 |
| 敵Counter | Hardまでは通常候補にも入れる、Master以上は反応専用を暫定案。反応入口と通常入口は同一Counter要求へ集約 | Hard境界要確認 |
| 敵Break | `CurrentState == BreakOut`中はAI要求禁止。終了イベント後、共通復帰ルールに従って観測へ戻る | 合意ルール/共通処理実装待ち |
| 敵Rest | 適格候補としてのみ開始。Rest被弾中断と回復量は共通Combatルールを使う | 提案。中断の共通仕様要確認 |
| 敵Technique | Gaugeを共通値で持つ方針を推奨するが、敵が使うか、敵QTEをどう扱うか未決のためMVP候補から保留 | 確認待ち |

### 5.4 TechniqueとCounterの一意な解決

連撃は一つの`ActionSequenceId`を持つ。Resolverは以下を満たす必要があります。

```text
Technique sequence start
  ├─ targetが初撃判定時にCounter有効
  │    ├─ Technique初撃ダメージを適用しない
  │    ├─ 発動者BreakCountを1だけ減らす
  │    ├─ CounterTechnique反撃シーケンスを開始（軽減率/基準は確定待ち）
  │    └─ 元Techniqueの残り4段を中止
  └─ Counter不成立
       ├─ 通常Technique段を一度適用（防御側BreakCountは減らさない）
       └─ 2〜5段を継続。ただしKO/終局なら残り段を中止
```

Counter反撃連撃の段ごとの再Counterはしない案を推奨します（反射無限ループ防止）。これは変更仕様02で明示されていないため確認事項に残します。初撃Counterの受付可能時間が第一段のダメージ解決直前か、技成功後の一定Windowかも現コードだけでは確定できません。

被弾を受けてもQTE状態を継続する処理と、HP 0時QTEを終了させる処理は別イベントとして扱います。`DamageTaken`だけでTechniqueをCancelせず、`HealthChanged(0)`/MatchEndedで終局ガードを発火します。遅延Coroutine/AnimationEventはSequenceIdとMatchEndedで無効化します。

## 6. 難易度・個体パラメータ

AI判断値を`CombatantData`の戦闘能力値へ混ぜず、次の責務で分割します。

### 共有Combatデータ

- HP / Power / Stamina / BreakCount / TechniqueGauge / Rest回復など、両者が持つ戦闘状態と値。
- 行動Cost、攻撃段の解決、Counter有効時間、Break、KOの共通規則。
- 敵だけの倍率はDifficulty/Profileから共通値に適用し、Resolverには最終値を渡す。

### 敵AI専用ルール

- 行動候補の有効/無効、Attack/Rest等の重み、待機時間。
- Reactive Counter率、反応遅延、対象Action種類。
- Master以上の反復入力窓・回数・再反応クールダウン。
- 複合Attackの条件・抽選率。
- `MaxStaminaMultiplier`、各ActionCostMultiplier、Rest回復率Multiplier等（04記載の難易度倍率方式）。
- `TauntThreatRule`と`TechniqueUseRule`は仕様決定後に追加する。現状のTaunt行動誘発を合意済みとみなさない。

`EnemyAIDifficultySO`はInspector/Unity専用の保存形式、`DifficultyRules`は単体テスト用の純粋C#値として分けます。SO値を開始時に検証・Clampし、試合中にアセットを直接変更しません。敵タイプのSOは難易度倍率に個性差（例：Counter得意、連撃型）を重ねるだけとし、候補条件を持つのは一層に限定します。

## 7. イベント・Tick接続

推奨更新系列は以下です。

```text
BattleSceneBridge.Update(deltaTime)
  → BattleSession.Tick(deltaTime)
       → Self.Tick / Opponent.Tick
       → OpponentEventRelayが蓄積したイベントの取り込み
       → IOpponentAI.Observe / TryDecide
       → OpponentCombatAdapterがIntentをRequestAction(Opponent, ...)
       → 共通CombatResolver
       → Context event (StateChanged / DamageTaken / HealthChanged / Break / Technique)
       → Relay / View / QTE
```

実装上の制約:

- Opponent AIをUnity `Update()`で別にTickしない。二重Tick・フレーム順の揺れを防ぐ。
- `BattleSession.Tick`のキー入力デバッグ分岐は本番挙動から除く。
- イベント購読はBridge/Relayの所有スコープでBind時に登録し、OnDisable/Dispose時に解除する。試合再生成で旧Sessionの購読が残らないようにする。
- イベント発生中に同フレームでAIが再入しないよう、Relayはイベントをqueueし、Sessionの所定フェーズで処理する。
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
- 仕様02の初撃Counter反撃と倍率未決部分を確定。

### Phase 1: AI MVP

- Core decision engine、観測snapshot、Intent、乱数注入。
- Easy〜NormalのAttack/Rest候補と予兆を接続。
- Hard以降の反応CounterはHard境界確認後に有効化。
- Technique中の攻撃誘発を優先処理として実装。
- Bridge lifecycle、debug input除去、Session単一Tick。

### Phase 2: 上位難易度・データ差替

- PlayerPatternTracker、Master反復適応。
- Transcendentの二段攻撃と防御Window。
- SOで難易度と敵タイプを差し替え、コスト/回復倍率を適用。
- 敵Taunt反応と敵Techniqueは確認後に追加。

### Phase 3: asmdef分離

- Combat RuntimeをRuntime asmdefへ移せるようEditor-only参照を除く。
- EnemyAI.Core→EnemyAI.Data/Presentationの一方向依存を設定。
- asmdef導入後、Scene/Prefabのクラス参照、Unity build compile、既存ユーザー入力を検証。

## 10. 単体テスト・検証観点

CoreはUnityEngineなしでテストします（テストコードは別途テストAssemblyで実施）。

- 乱数seed固定時の候補選択再現、重み0/候補0/確率境界。
- Break/KO/Busy時にIntentを作らない。
- Cost不足Actionが候補外となり、拒否時に再入連打しない。
- Taunt/Attack/Techniqueイベント重複配送を一度だけ記録。
- Technique中被弾はPunishPendingとなり、行動可能時にAttackを優先、QTE中断/Break減少をAIから要求しない。
- 初撃Counterなら5段目までの通常ダメージなし、発動者BreakCount -1一回、反撃5段だけ一度。2段目以後のCounterは起こらない。
- 通常Technique命中で防御側BreakCount不変。
- HP 0/MatchEnded後に連撃残段・Rest回復・予約反応が実行されない。
- PatternTrackerが窓外入力を捨て、Master条件成立時だけ反応候補を作る。
- Reset後に前試合の予約Action/履歴/イベントが残らない。

Unity統合検証ではBridge Bind/Unbind、Opponent View、Debug入力併走、QTE UI、AnimationEvent欠落/二重、Scene再入場、実際の難易度SO参照、全試合終局を確認します。テスト/Play Modeは本書作成時点では実行していません。

## 11. 利用者確認が必要な項目

1. **Tauntの意味：** プレイヤーTauntは変更仕様02どおり自分のTechniqueGaugeを上げるだけか。それに加え、敵の攻撃意欲を上げる効果も必要か。
2. **敵Technique：** 敵もTechniqueGaugeをプレイヤーと同じ規則で上げ、Techniqueを使用するか。使う場合、敵用QTEなしでAI成功扱いにするのか、別の予兆/成功条件にするのか。
3. **Counter境界：** Hardは通常行動候補にCounterを含め、Master以上だけ反応専用という仮置きでよいか。
4. **初撃Counter反撃：** 反撃5連撃中の再Counterはなし、初撃Counter Windowは攻撃段1の判定直前、という提案でよいか。軽減倍率・ダメージ基準・1段あたり/合計ダメージも数値決定が必要。
5. **asmdef範囲：** 今後Core/Presentationのasmdef境界を設ける際、既存`Features/Combat`のRuntime asmdef化を別工程として含めるか。現時点では未導入のまま論理層分離を先行する案。
