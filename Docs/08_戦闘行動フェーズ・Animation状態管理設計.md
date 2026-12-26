# 戦闘行動フェーズ・Animation状態管理設計

## 文書の目的

Enemy Transcendentの攻撃予備動作中のダメージタイミング、行動中の入力排他、Animation Boolの重複所有を調査し、合意済み仕様に沿った初回実装内容と確認手順を管理する。コード/Animator Controllerは初回実装済み。Unity Editor/Play Modeでの動作確認と数値調整は未実施。

この文書では、コードから確認できた事実、利用者回答で確定したルール、実装時に守る契約を区別する。

## 調査結果の要約

### 攻撃予備動作中の被ダメージ

Enemyの攻撃予備動作は、AIが`RequestAction(Opponent, FingerStrike)`を受け付けた時点で`CurrentState=FingerStrike`となり、Bridgeが`opponentAttackPending`と`attackTelegraphRemaining`を保持して進行させる。予備動作時間が経過すると`RequestAction(FingerStrike, active:false)`でImpactを要求する。QTE/予兆タイマーはダメージを直接適用せず、Impact AnimationEvent relayが戦闘モデルへ通知する。

直近のCombatResolver変更は、被弾対象がFingerStrike状態なら通常ダメージを適用した後、Hit状態へ遷移させない。これにより攻撃状態・予約予兆は残るが、被弾側のHP減少自体は許可する。利用者回答により、相手のStartup中に攻撃側Impactが到達した場合もダメージを適用し、その被弾では進行中FingerStrikeを中断しない方針を確定した。これはStartup無敵の指定ではない。別途、FingerStrike自身が与えるDamageはコマンド受付時や予備動作開始時ではなく、そのFingerStrikeのImpact後に必ず適用する。

関連接続:

```text
OpponentAI intent Attack
  → RequestAction(Opponent, FingerStrike)
  → CombatantState = FingerStrike
  → opponentAttackPending / telegraph timer
  → RequestAction(Opponent, FingerStrike, active:false) [Impact要求]
  → Impact AnimationEvent relay
  → FingerStrike.CommitImpact [一度だけ]
  → CombatActionResolver.OnFingerStrikeHit
  → CombatResolver.ApplyDamage
```

Player clipのDamage eventは0.125秒、Enemy clipは0.16666667秒、完了eventは両方0.24秒に設定した。ImpactからのController退出はExitTime 1。Counter/Break/Hit等でFingerStrike状態を離れたときContextがSequenceをCancelし、KO時はBridgeが両者の未完了SequenceをCancelする。後着eventはphase/SequenceId照合で無効化する。Impactは専用Trigger `FingerStrikeImpact`から開始し、キャンセル時のFingerStrike Bool falseが誤ってImpactを再生しないようにした。

通常ダメージがFingerStrike状態をHitに変えないため、`OnOpponentStateChanged`は攻撃予約を解除しない。一方、Counter成立時はCounter専用Damage経路が攻撃者をHit/Breakへ移すため中断する。Break成立でも中断する。これは確定した「通常被弾は攻撃継続、Counter/Breakは専用中断」という規則。

### Player Animationの頻繁な切り替わり

Playerの入力は`PlayerCommandInput`がState/Health/Stamina変更を受け、各ボタンの有効可否を`BattleSession.CanRequestAction`で再評価する。CanvasGroupは終局時だけ閉じる。RequestActionも同じCanRequestActionを使うため、UIの見た目とSessionの最終受付が同じ条件を共有する。

FingerStrike状態はImpact要求やDamage commitでは終了せず、完了AnimationEventまで維持する。Button再有効化はSequence完了後の状態変更で行う。連続クリックの実挙動とAnimator遷移はUnity Play Modeで確認する。

確認された責務の重なり:

- 実装前の`CombatantView.Bind`は`FingerStrike.OnFingerStrike`と`CombatantContext.StateChanged`の双方から同じAnimator Boolを書いていた。
- 初回実装でFingerStrike Boolの書込を`OnFingerStrikeChanged`一箇所に集約した。`StateChanged`はHit等の状態演出を扱い、Impact開始は専用Triggerを同Viewから書く。
- `Rest`は独自のRestイベント、`Break`と`Taunt`も専用Boolイベントで制御され、Animatorの他のBool/TriggerとAny State遷移で合流する。
- 実装前は`PlayerCommandInput.CheckCommandInteraction`がスタミナでButton.interactableを書き換え、状態排他をCanvasGroup.interactableで別管理していた。初回実装で状態/終局/スタミナの判定を`RefreshButtons`へ集約し、StateChangedとStaminaChangedの両方から再評価する。

同じ値を二度書くことだけでAnimatorが必ず切り替わるとは断定できない。初回実装は二重書込と入力可否の競合を除去したが、Animation遷移やAnimationEvent接続の実動作確認にはUnity Play Mode上のAnimator parameter/state traceが必要。

## 当初調査時点の矛盾（下記の確定回答で更新）

| 項目 | 合意/設計上の文言 | 現行実装 | 判断が必要なこと |
|---|---|---|---|
| FingerStrike予備動作中の通常被弾 | Player/Opponent共通。通常Damage適用、進行中Attackは継続 | HP Damage適用。Hit遷移とHit Animation抑制 | 確定。Startup無敵は設けない |
| Counter | 専用の反撃。成立時に元攻撃者を中断 | CounterDamage経路は通常攻撃の非中断規則を迂回してHit/Breakへ遷移 | 確定。Startup/Attackの中断手段 |
| 攻撃予備動作と命中 | Startup/Impact/完了を順に処理 | FingerStrikePhaseとSequenceIdを追加。Enemy側は予兆timerを保持 | 初回実装済み。汎用全行動Sequence化は後工程 |
| Animation Bool所有者 | AnimatorをViewが更新 | 初回実装でFingerStrike BoolをFingerStrike event購読一箇所に集約。Impact専用Triggerを追加 | 実装済み。Play Mode遷移確認は未実施 |
| 高速コマンド/入力 | 行動中は受付不可。連打/入力Bufferなし | UIとRequestActionがBattleSession.CanRequestActionを共有 | 初回実装済み。ボタン連打/同フレーム確認は未実施 |

## 管理モデルと実装範囲

### 1. 行動をフェーズ付きSequenceにする

今回の初回実装ではFingerStrikeに`FingerStrikePhase`と単調増加する`SequenceId`を持たせた。全行動を汎用ActionSequenceへ統合する変更は含めず、Rest/Technique/Counter等の既存所有者をそのまま置き換えない。

```text
Idle
  → Startup (予備動作/QTE)
  → ImpactRequested (AnimatorにImpactを要求)
  → ImpactCommitted (AnimationEventでDamageを一回適用)
  → Completed (Impact clip終端event)
  → Idle
```

中断時は`Cancelled`へ移る。Commit/Complete eventはSequenceIdと現在phaseの両方を照合する。Enemyの連撃は前段CompletedでCurrentStateがNoneに戻った後だけ次段を開始する。Startup/Recovery秒数の汎用管理、AnimationEvent欠落時のtimeout/fallbackは未実装のためPlay Modeで確認し、必要なら次工程で追加する。

### 2. 被弾ポリシーを状態×DamageKindで定義

確定方針は通常Startup中にDamageを受けてもStartup/攻撃予約を維持し、Counter成功は攻撃を中断すること。

利用者回答によりStartup無敵は採用しない。通常被弾時はDamageを適用しながら進行中Attackを継続する。別の規則として、Attackが与えるDamage commitは必ずそのAttack自身のImpact後に行う。被弾側Startupの継続と、攻撃側ImpactのDamageタイミングを混同しない。追加修正としてTechniqueSuccess状態中もDamageを適用し、Hit状態/Hit Animationへの遷移を抑止する。CounterでBreakが成立した場合はBreakOutを優先する。

| 被弾対象phase | 通常FingerStrike | Technique | Counter成立 | 効果 |
|---|---|---|---|---|
| Startup | Damage適用、行動継続（確定） | Damage適用、共通Techniqueルール維持 | Damage/Break適用、Startup中断 | 既定の読み合い |
| Active | Damage適用、双方の同時処理順を定義 | Damage適用 | Counterルールで置換/反撃 | 多段/同フレーム規則が必要 |
| Recovery | Damage適用、通常Hit/Stun | 共通Techniqueルールに従う | 通常Counter可否に従う | 次行動までの隙 |
| Rest | Damage適用、Rest中断 | Damage適用、Rest中断 | Counterの通常解決 | Restの回復は中断時刻まで |
| Technique QTE | 合意済み: QTE継続、Damage適用、Break減少なし | Damage適用、Sequence継続 | 初撃Window仕様に従う | HP 0は終局優先 |
| TechniqueSuccess | Damage適用、Success状態/Animation維持 | Damage適用、Success状態/Animation維持 | Success維持。ただしBreak成立時はBreakOut | Hit animationで成功演出を隠さない |

### 3. GameplayからAnimatorへの一方向投影

- CombatantContextのCurrentStateとFingerStrikeのphase/SequenceIdがGameplay上の唯一のsource of truth。
- Viewは状態変更を一か所で受け、Animator parameterを同期的に投影する。
- FingerStrike BoolをActionイベントとStateChangedの両方から書く構成を廃止対象とする。QTE開始通知とAnimation状態同期を別イベントに分ける場合も、Animator parameterの書き込み元は一つにする。
- BoolはRest中など持続状態の表現に使う。Hit、CounterSuccessなど一回だけの表現はTrigger/明示的なAnimationRequestとし、終了処理が状態モデルへ逆流しないようにする。
- `FingerStrikeImpactRelay`はImpact要求時にSequenceIdを保持し、Commit/Complete時にモデル側で現SequenceIdと照合する。
- StateChangedは状態の確定後に一度だけ発行し、演出通知は同じ変化を再度Boolへ書き込まない。

### 4. 入力受付とUIの単一可否モデル

利用者回答により連打入力は拒否し、入力バッファは設けない。実装済みの`BattleSession.CanRequestAction(actor, action)`を共通判定元にし、Player UIの表示可否とRequestAction受理を同じ規則から算出する。UIはAvailabilityの投影、Sessionは最終拒否権を持つ。スタミナ変更だけでロック解除されず、状態変更時にも同じ条件を再評価する。

## 利用者回答で確定したルール

| 決定事項 | 確定ルール | 実装契約 |
|---|---|---|
| FingerStrike自身のDamage | Impact後に必ず適用 | DamageはImpact eventで一回だけcommit。Attack開始やQTE開始/終了だけではDamageを出さない |
| 予備動作中の相手からの通常Damage | 通常Damageは受ける。進行中Attackは継続 | 被弾側がStartup中ならHPを減らすがHitへ遷移させず、予約Impactを保持 |
| Counter/Break | 中断境界を確定 | Counter成功またはBreak成立は進行中Startup/攻撃を中断し、後続Impactを破棄 |
| 行動中入力 | 押下不可。連打は拒否。Bufferなし | UIを無効化し、RequestActionも同一Availability規則で拒否。スタミナ更新のみでUIを再有効化しない |
| Animation parameter | フェーズ/行動設計と同時に単一所有者へ整理 | Gameplay state/phaseからPresenter一箇所がAnimatorへ出力。Action eventとStateChangedの重複書込を除去 |

## Startup / Impact / Recoveryの初期計測目安

対象はUnityroomで遊ぶ、ある程度ゲームに慣れた層。まず既存AI予兆時間をStartupの仮基準として使い、Impact直後からダメージ適用、予兆開始からImpactまでを計測する。

| 難易度 | Startup/Telegraph 初期基準 | 位置づけ |
|---|---:|---|
| Easy | 1.40秒 | 予兆を見て理解・反応できる時間 |
| Normal | 1.10秒 | 標準テンポ |
| Hard | 0.90秒 | 見てから判断する猶予を短くする |
| Master | 0.80秒 | 反復や行動傾向の予測も必要 |
| Transcendent | 0.75秒 | 上級者向け。予兆自体は視認可能に保つ |

これらは現行DifficultyRulesの予兆値であり、Impactアニメーションと同期したプレイ計測値ではない。Recoveryの基準値は別途Animation clip/stateの長さを測る。Counter有効時間は現行0.30秒を維持し、QTE停止時刻との成否ログから調整する。最初は既存値を測定開始値として扱い、一度にStartup/Recovery/Counterを全部変更しない。

## 実装工程と進捗

1. **確定仕様を実装契約化 — 完了:** Impact後Damage、Startup通常被弾はDamageあり/行動継続、Counter/Break中断、行動中入力なし、BufferなしをPlayer/Enemy共通扱いにした。
2. **戦闘モデル整理 — 初回実装:** `FingerStrikePhase` / `SequenceId`でStartup、Impact要求、Damage commit、完了、Cancelを管理。通常行動DamageはAnimationEvent commitで一回だけ。
3. **Animator接続 — 初回実装:** CombatantViewがAnimator parameterを投影。Impact開始は専用Trigger。両Impact clipにDamage/完了AnimationEventを追加し、Impact退出をExitTime 1へ設定。
4. **入力可否統一 — 初回実装:** `BattleSession.CanRequestAction`をUI表示と行動受付で共有。Buttonごとのスタミナ条件も同じAPIから評価する。
5. **Enemy予約と連撃 — 初回実装:** 予兆timerはImpact要求を出すだけ。連撃は前段の完了後に次のStartupを開始する。
6. **資料同期 — 初回実装:** 02仕様、05詳細設計、06フロー、08本書を現コードへ更新。
7. **Unity Editor/Play Mode確認 — 未実施:** AnimationEventがAnimator child上のRelayへ届くか、Impact timing、Counter/Break割り込み、二段目、連打、KOを確認する。検証結果を実測で追記する。
8. **難易度調整 — 未実施:** Unityroom想定の各難易度10試合/1〜3分目標を測り、Startup/Recovery/Counter窓を順に調整する。

## 必須検証ケース

- Enemy TranscendentのStartup中にPlayerが通常攻撃: 双方のImpact後Damage、予兆維持、命中が一度だけ成立。
- Enemy Startup中にPlayer Counter: Counter成立時だけEnemy Sequenceが中断し、未成立なら攻撃予定が残る。
- Player Startup中にEnemy通常攻撃: Enemyと同じルールが適用される。
- Startup中にTechnique hit: QTEやAttack phaseの合意ルールを破らず、Damageが多段分だけ発生。
- 連続クリック/同一フレーム複数入力: Sessionが一行動だけ受理し、共通CanRequestActionとUI/Animatorが状態と食い違わない。
- Hit/Break/KO/Scene disableがSequence中に発生: Cancel済みSequenceのAnimationEvent、後続予約、入力が無効化される。
- Animator Bool/Triggerを連続観測し、各GameState遷移につき該当parameter更新が一度だけ行われる。

## 実測で調整する項目

1. Unityroom想定の「ある程度ゲーム経験のある層」で、各難易度10試合の勝率と1〜3分目標を計測する。
2. Startup/Telegraphは既存値を初回基準とし、QTE所要時間・Impact到達率・Counter成功率で前後を調整する。
3. Recovery実時間はAnimator clip/stateとCombat phaseの双方を計測してから決める。現行Hit 0.25秒をそのままAttack Recoveryと見なさない。
4. Counter窓は現行0.30秒を基準にする。QTE停止時刻との重なりと成功率を難易度別に記録し、範囲調整する。
5. Unity Play ModeでAnimator parameter/state traceを取り、Boolが頻繁に反転する原因が二重書込かAny State競合かを分離する。

## 関連ソース

- `Assets/Scripts/Features/Combat/BattleSession.cs` — 共通行動受付、通常行動中の入力拒否。
- `Assets/Scripts/Features/Combat/BattleSceneBridge.cs` — Enemy予兆タイマーと反応Counter予約。
- `Assets/Scripts/Features/Combat/CombatActionResolver.cs` — Damage適用、通常被弾とCounterの状態遷移。
- `Assets/Scripts/Features/Combat/CombatStateMachine.cs` — 現行単一CurrentStateの寿命。
- `Assets/Scripts/Features/Combat/Presentation/PlayerCommandInput.cs` — CanvasGroup/Button可否。
- `Assets/Scripts/Features/Combat/View/CombatantView.cs` — Gameplay eventからAnimator/UIへの接続。
- `Assets/Animator/Player/PlayerHand.controller` / `Assets/Animator/Enemy/EnemyHand.controller` — Bool/Trigger条件とAny State遷移。
