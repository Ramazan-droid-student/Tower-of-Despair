using System;
using System.Collections.Generic;
using UnityEngine;

namespace TeamGame.TowerDefense
{
    internal enum Hero { Rapid, Area, Stun }
    internal enum TargetPriority { First, Last, Boss, HighestHp }
    internal enum AttackKind { AirFist, Rasenshuriken, SasukeChidori, Kirin, Amaterasu, KakashiChidori,
        Getsuga, BlackGetsuga, Cero, Sokatsui, Tsukishiro, Hakuren, Shirafune, Juhaku, HakkaNoTogame,
        Kojaku, SanreiKojaku, LetztStil,
        Pistol, KongGun, LightningThrow, PartyTable, DiableJambe, IfritJambe, Onigiri, PurgatoryOnigiri, KingOfHell }
    internal enum EnemyKind { Soldier, Boss }

    internal sealed class TowerCombat
    {
        private readonly int world;
        internal const float LeafAreaPower=1.05f,AreaPower=1.18f,ControlPower=1.20f,RapidVsArmor=.65f,AreaVsArmor=1.35f,Exposure=1.3f;

        private readonly List<Enemy> Enemies = new();
        internal IReadOnlyList<Enemy> Targets => Enemies;
        private readonly Dictionary<BossWalker, Enemy> enemiesByActor = new();
        internal readonly List<Effect> Effects = new();
        internal event Action<bool, AttackKind?> AttackPlayed;

        internal TowerCombat(int world) { this.world = world; }

        internal float MoveDelta(BossWalker actor, float time)
        {
            if (!enemiesByActor.TryGetValue(actor, out Enemy enemy)) return time;
            return Mathf.Max(0, time - enemy.Stun) * (enemy.Slow > 0 ? .55f : 1);
        }

        internal void Reset()
        {
            Enemies.Clear();
            enemiesByActor.Clear();
            Effects.Clear();
        }

        internal void Tick(float time, PrototypeGame game)
        {
            for (int i = Enemies.Count - 1; i >= 0; i--)
            {
                Enemy enemy = Enemies[i];
                if (enemy.Alive) continue;
                enemiesByActor.Remove(enemy.Actor);
                Enemies.RemoveAt(i);
            }
            foreach (BossWalker actor in game.Active)
            {
                if (!actor || actor.Finished || enemiesByActor.ContainsKey(actor)) continue;
                var enemy = new Enemy { Actor = actor };
                enemiesByActor.Add(actor, enemy);
                Enemies.Add(enemy);
            }
            for (int i = Effects.Count - 1; i >= 0; i--)
            {
                Effect effect = Effects[i];
                effect.Time -= time;
                if (effect.Time > 0) continue;
                Effects.RemoveAt(i);
                if (effect.Target != null) ResolveAttack(effect);
            }
            foreach (Enemy enemy in Enemies)
            {
                if (!enemy.Alive) continue;
                enemy.lastPosition = enemy.Position;
                TickStatuses(enemy, time);
                enemy.Stun = Mathf.Max(0, enemy.Stun - time);
                enemy.Slow = Mathf.Max(0, enemy.Slow - time);
                enemy.Exposed=Mathf.Max(0,enemy.Exposed-time);
            }
            foreach (PrototypeTower tower in game.Towers)
                if (tower) TickTower(tower, time, game.Decoys);
        }

        internal static int Price(Hero hero) => hero switch
        {
            Hero.Rapid => 85,
            Hero.Area => 105,
            _ => 125
        };

        internal sealed class Tower
        {
            internal readonly Hero Kind;
            internal int Level = 1;
            internal int Invested;
            internal float ShotCooldown;
            internal float AttackPose;
            internal Enemy PoseTarget;
            internal float PoseRecovery;
            internal float EvolutionTime;
            internal int EvolutionFrom;
            internal float PoseDuration;
            internal AttackKind PoseAttack;
            internal TargetPriority Priority;
            internal int World;
            internal int Dance;
            private static readonly AttackKind[] Shikai = { AttackKind.Tsukishiro, AttackKind.Hakuren, AttackKind.Shirafune, AttackKind.Juhaku };
            internal AttackKind Attack => World == 2 ? Kind switch
            {
                Hero.Rapid => Level == 1 ? AttackKind.Pistol : Level == 2 ? AttackKind.KongGun : AttackKind.LightningThrow,
                Hero.Area => Level == 1 ? AttackKind.PartyTable : Level == 2 ? AttackKind.DiableJambe : AttackKind.IfritJambe,
                _ => Level == 1 ? AttackKind.Onigiri : Level == 2 ? AttackKind.PurgatoryOnigiri : AttackKind.KingOfHell
            } : World == 1 ? Kind switch
            {
                Hero.Rapid => Level == 1 ? AttackKind.Getsuga : Level == 2 ? AttackKind.BlackGetsuga : AttackKind.Cero,
                Hero.Area => Level == 1 ? AttackKind.Sokatsui : Level == 2 ? Shikai[Dance] : AttackKind.HakkaNoTogame,
                _ => Level == 1 ? AttackKind.Kojaku : Level == 2 ? AttackKind.SanreiKojaku : AttackKind.LetztStil
            } : Kind switch
            {
                Hero.Rapid => Level == 1 ? AttackKind.AirFist : AttackKind.Rasenshuriken,
                Hero.Area => Level == 1 ? AttackKind.SasukeChidori : Level == 2 ? AttackKind.Kirin : AttackKind.Amaterasu,
                _ => AttackKind.KakashiChidori
            };
            internal float Windup => Attack switch
            {
                AttackKind.Rasenshuriken => .34f,
                AttackKind.Pistol => .24f,
                AttackKind.KongGun => .49f,
                AttackKind.LightningThrow => .64f,
                AttackKind.PartyTable or AttackKind.Onigiri => .32f,
                AttackKind.DiableJambe or AttackKind.PurgatoryOnigiri => .45f,
                AttackKind.IfritJambe or AttackKind.KingOfHell => .53f,
                AttackKind.Cero or AttackKind.HakkaNoTogame => .66f,
                AttackKind.Tsukishiro or AttackKind.Juhaku => .42f,
                AttackKind.Shirafune => .22f,
                AttackKind.Getsuga or AttackKind.BlackGetsuga or AttackKind.Sokatsui or AttackKind.Hakuren => .36f,
                AttackKind.Kojaku or AttackKind.SanreiKojaku or AttackKind.LetztStil => .30f,
                AttackKind.Kirin => .85f,
                AttackKind.Amaterasu => .29f,
                AttackKind.KakashiChidori => .42f,
                AttackKind.SasukeChidori => .24f,
                _ => .12f
            };
            internal bool FacingLeft;
            internal int UpgradePrice => Price(Kind) / 2 + Level * 35;
            internal int SellPrice => Invested * 65 / 100;
            internal float Damage => Mathf.Round(BaseDamage * (Kind==Hero.Area?(World==0?LeafAreaPower:AreaPower):Kind==Hero.Stun?ControlPower:1f));
            private float BaseDamage => World == 2 ? Kind switch
            {
                Hero.Rapid => Level == 1 ? 28 : Level == 2 ? 66 : 94,
                Hero.Area => Level == 1 ? 18 : Level == 2 ? 33 : 43,
                _ => Level == 1 ? 44 : Level == 2 ? 60 : 81
            } : World == 1 ? Kind switch
            {
                Hero.Rapid => Level == 1 ? 27 : Level == 2 ? 53 : 97,
                Hero.Area => Level == 1 ? 29 : Level == 2 ? 38 : 57,
                _ => 46 + (Level - 1) * 22
            } : World == 0 ? Attack switch
            {
                AttackKind.AirFist => 21,
                AttackKind.Rasenshuriken => Level == 2 ? 40 : 53,
                AttackKind.SasukeChidori => 64,
                AttackKind.Kirin => 130,
                AttackKind.Amaterasu => 130,
                _ => 64 + (Level - 1) * 24
            } : (Kind == Hero.Rapid ? 21 : Kind == Hero.Area ? 9 : 64) * (1f + (Level - 1) * .38f);
            internal float Range => (Kind == Hero.Rapid ? 3.15f : Kind == Hero.Area ? 3.65f : 2.85f) + (Level - 1) * .38f;
            internal float Interval => World == 2 ? Kind switch
            {
                Hero.Rapid => Level == 1 ? .72f : Level == 2 ? 1.32f : 1.7f,
                Hero.Area => Level == 1 ? 1.18f : Level == 2 ? 1.42f : 1.65f,
                _ => Level == 1 ? 1.75f : Level == 2 ? 1.98f : 2.22f
            } : World == 1 ? Kind switch
            {
                Hero.Rapid => Level == 1 ? .78f : Level == 2 ? 1.19f : 1.75f,
                Hero.Area => Level == 1 ? 1.28f : Level == 2 ? 1.58f : 2.3f,
                _ => 2.05f - (Level - 1) * .18f
            } : World == 0 ? Attack switch
            {
                AttackKind.AirFist => .52f,
                AttackKind.Rasenshuriken => Level == 2 ? .76f : .64f,
                AttackKind.SasukeChidori => 1.55f,
                AttackKind.Kirin => 2.6f,
                AttackKind.Amaterasu => 2.2f,
                _ => 2.2f - (Level - 1) * .22f
            } : (Kind == Hero.Rapid ? .56f : Kind == Hero.Area ? 1.4f : 2.2f) * (1f - (Level - 1) * .12f);
            internal Tower(Hero hero)
            {
                Kind = hero;
                Invested = Price(hero);
            }
        }

        internal sealed class Enemy
        {
            internal BossWalker Actor;
            internal AizenDecoy Decoy;
            internal bool Alive => Decoy ? Decoy.Alive : Actor && !Actor.Finished;
            internal EnemyKind Kind => Actor && Actor.Ability ? EnemyKind.Boss : EnemyKind.Soldier;
            internal Vector2 Position => Decoy ? (Vector2)Decoy.transform.position : Actor ? (Vector2)Actor.transform.position : lastPosition;
            internal Vector2 lastPosition;
            internal float Travelled => Actor ? Actor.DistanceTravelled : 0;
            internal float Hp => !Alive ? 0 : Decoy ? 1 : Actor.Health;
            internal float Stun;
            internal float Burn;
            internal float BurnCooldown;
            internal float BurnTick;
            internal float StunCooldown;
            internal float Slow,Exposed;
            internal float Frostfire;
            internal float FrostfireTick;
            internal float PirateBurnTime;
            internal float PirateBurnTick;
            internal int PirateBurnLevel;
        }

        internal sealed class Effect
        {
            internal Vector2 From;
            internal Vector2 To;
            internal Hero Hero;
            internal float Time;
            internal AttackKind? Attack;
            internal Enemy Target;
            internal float Duration;
            internal float Damage;
            internal int Level;
        }

        private void TickTower(PrototypeTower owner, float time, List<AizenDecoy> decoys)
        {
            Tower tower = owner.Combat;
            tower.AttackPose = Mathf.Max(0, tower.AttackPose - time);
            if (tower.AttackPose <= 0) tower.PoseTarget = null;
            tower.ShotCooldown = Mathf.Max(0, tower.ShotCooldown - time * owner.FireRateMultiplier);
            if (tower.EvolutionTime > 0)
            {
                if (tower.AttackPose <= 0) tower.EvolutionTime = Mathf.Max(0, tower.EvolutionTime - time);
                if (tower.EvolutionTime > 0) return;
            }
            if (tower.ShotCooldown > 0 || owner.damage <= 0) return;

            Vector2 origin = owner.transform.position;
            float closest = tower.Range * tower.Range;
            AizenDecoy phantom = null;
            foreach (AizenDecoy decoy in decoys)
            {
                if (!decoy || !decoy.Alive) continue;
                float distance = ((Vector2)decoy.transform.position - origin).sqrMagnitude;
                if (distance > closest) continue;
                closest = distance;
                phantom = decoy;
            }
            Enemy target = phantom
                ? new Enemy { Decoy = phantom, lastPosition = phantom.transform.position }
                : FindTarget(origin, tower.Range, tower.Priority);
            if (target == null) return;
            owner.RecordShot();
            QueueAttack(tower, origin, target);
        }

        private Enemy FindTarget(Vector2 position, float range, TargetPriority priority = TargetPriority.First)
        {
            Enemy best = null;
            foreach (Enemy enemy in Enemies)
            {
                if (enemy.Hp <= 0 || (enemy.Actor.Ability && enemy.Actor.Ability.BlocksDamage) || (enemy.Position - position).sqrMagnitude > range * range) continue;
                if (best == null || IsPreferred(enemy, best, priority)) best = enemy;
            }
            return best;
        }

        private static bool IsPreferred(Enemy candidate, Enemy best, TargetPriority priority)
        {
            if (priority == TargetPriority.Last) return candidate.Travelled < best.Travelled;
            if (priority == TargetPriority.HighestHp && candidate.Hp != best.Hp) return candidate.Hp > best.Hp;
            if (priority == TargetPriority.Boss && candidate.Kind != best.Kind)
            {
                if (candidate.Kind == EnemyKind.Boss) return true;
                if (best.Kind == EnemyKind.Boss) return false;
            }
            return candidate.Travelled > best.Travelled;
        }

        private void QueueAttack(Tower tower, Vector2 origin, Enemy target)
        {
            tower.ShotCooldown = tower.Interval;
            tower.PoseAttack = tower.Attack;
            tower.PoseRecovery = tower.PoseAttack is AttackKind.KongGun or AttackKind.LightningThrow ? .34f : .14f;
            tower.PoseDuration = tower.Windup + tower.PoseRecovery;
            tower.PoseTarget = target;
            tower.AttackPose = tower.PoseDuration;
            tower.FacingLeft = target.Position.x < origin.x;
            Effects.Add(new Effect
            {
                From = origin, To = target.Position, Hero = tower.Kind, Attack = tower.Attack,
                Target = target, Damage = tower.Damage, Level = tower.Level,
                Time = tower.Windup, Duration = tower.Windup
            });
            if (world == 1 && tower.Kind == Hero.Area && tower.Level == 2)
                tower.Dance = (tower.Dance + 1) % 4;
        }

        private void ResolveAttack(Effect cast)
        {
            Enemy target = cast.Target;
            if (!target.Alive) return;

            Vector2 impact = target.Position;
            if (world == 1 && cast.Attack == AttackKind.Cero)
                impact += (impact - cast.From).normalized * .85f;
            if (target.Decoy) target.Decoy.Hit();
            else if (world == 2) ResolvePirateHit(cast, target);
            else if (world == 1) ResolveSoulHit(cast, target, impact);
            else {
                Hit(target,cast,cast.Damage);
                if(cast.Hero==Hero.Area){
                    float radius=.85f+.2f*cast.Level;
                    foreach(var near in Enemies)
                        if(near!=target && near.Alive && (near.Position-impact).sqrMagnitude<=radius*radius)
                            Hit(near,cast,cast.Damage*.65f);
                }
            }
            if (!target.Decoy && target.Hp > 0)
            {
                if (cast.Attack == AttackKind.Amaterasu && target.BurnCooldown <= 0)
                {
                    target.Burn = 3;
                    target.BurnTick = 1;
                    target.BurnCooldown = 6;
                }
                if (cast.Attack == AttackKind.KakashiChidori && target.StunCooldown <= 0 && target.Stun <= 0)
                {
                    Stun(target, .8f + cast.Level * .18f);
                    target.StunCooldown = target.Stun + .35f;
                }
            }
            Effects.Add(new Effect
            {
                From = cast.From, To = impact, Hero = cast.Hero, Attack = cast.Attack,
                Time = world > 0 ? .34f : .24f, Duration = world > 0 ? .34f : .24f
            });
            AttackPlayed?.Invoke(cast.Attack is AttackKind.Kirin or AttackKind.Rasenshuriken or AttackKind.Amaterasu or AttackKind.Cero or AttackKind.HakkaNoTogame or AttackKind.LightningThrow or AttackKind.KingOfHell, cast.Attack);
        }

        internal const float SoulEvolutionDuration = .64f;
        internal const float CeroHalfWidth = .55f;

        internal static float SoulAreaRadius(AttackKind? attack) => attack switch
        {
            AttackKind.HakkaNoTogame => 1.65f,
            AttackKind.Hakuren => 1.35f,
            AttackKind.Tsukishiro or AttackKind.BlackGetsuga => 1.2f,
            AttackKind.Juhaku or AttackKind.Sokatsui => .9f,
            AttackKind.Getsuga => .6f,
            _ => 0
        };

        private void ResolveSoulHit(Effect cast, Enemy target, Vector2 impact)
        {
            float radius = SoulAreaRadius(cast.Attack);
            bool beam = cast.Attack == AttackKind.Cero;
            Vector2 beamVector = impact - cast.From;
            float beamLengthSquared = beamVector.sqrMagnitude;
            foreach (Enemy enemy in Enemies)
            {
                if (enemy.Hp <= 0) continue;
                if (enemy != target)
                {
                    if (beam && beamLengthSquared > .0001f)
                    {
                        Vector2 offset = enemy.Position - cast.From;
                        float t = Vector2.Dot(offset, beamVector) / beamLengthSquared;
                        if (t < 0 || t > 1 || (offset - t * beamVector).sqrMagnitude > CeroHalfWidth * CeroHalfWidth)
                            continue;
                    }
                    else if (radius <= 0 || (enemy.Position - impact).sqrMagnitude > radius * radius)
                    {
                        continue;
                    }
                }
                Hit(enemy,cast, cast.Damage * (cast.Attack == AttackKind.Shirafune ? 1.55f : 1));
                if (enemy.Hp <= 0) continue;
                if (cast.Attack is AttackKind.Tsukishiro or AttackKind.Hakuren or AttackKind.Juhaku or AttackKind.HakkaNoTogame)
                    enemy.Slow = Mathf.Max(enemy.Slow, cast.Attack == AttackKind.Juhaku ? 1.6f : .9f);
                if (cast.Attack == AttackKind.HakkaNoTogame && enemy.Frostfire <= 0)
                {
                    enemy.Frostfire = 3;
                    enemy.FrostfireTick = 1;
                }
                if (cast.Hero == Hero.Stun && enemy.Stun <= 0 && enemy.StunCooldown <= 0)
                {
                    Stun(enemy, .55f + cast.Level * .16f);
                    enemy.StunCooldown = enemy.Stun + .35f;
                }
            }
        }

        internal static float PirateAreaRadius(AttackKind? attack) => attack switch
        {
            AttackKind.KongGun => .85f,
            AttackKind.LightningThrow => 1.55f,
            AttackKind.PartyTable => .75f,
            AttackKind.DiableJambe => .95f,
            AttackKind.IfritJambe => 1.25f,
            AttackKind.PurgatoryOnigiri => .85f,
            AttackKind.KingOfHell => 1.25f,
            _ => 0
        };

        private void ResolvePirateHit(Effect cast, Enemy target)
        {
            float radius = PirateAreaRadius(cast.Attack);
            foreach (Enemy enemy in Enemies)
            {
                if (enemy.Hp <= 0 || (enemy != target &&
                    (radius <= 0 || (enemy.Position - target.Position).sqrMagnitude > radius * radius))) continue;

                Hit(enemy,cast, cast.Damage);
                if (enemy.Hp <= 0) continue;
                if (cast.Hero == Hero.Area && enemy.PirateBurnTime <= 0)
                {
                    enemy.PirateBurnLevel = cast.Level;
                    enemy.PirateBurnTime = cast.Level == 3 ? 4 : 3;
                    enemy.PirateBurnTick = 1;
                }
                if (cast.Hero == Hero.Stun && enemy.Stun <= 0 && enemy.StunCooldown <= 0)
                {
                    Stun(enemy, .42f + cast.Level * .19f);
                    enemy.StunCooldown = enemy.Stun + .35f;
                }
            }
        }

        private static void TickStatuses(Enemy enemy, float time)
        {
            enemy.BurnCooldown = Mathf.Max(0, enemy.BurnCooldown - time);
            enemy.StunCooldown = Mathf.Max(0, enemy.StunCooldown - time);
            if (enemy.Hp <= 0) return;
            if (enemy.PirateBurnTime > 0)
            {
                enemy.PirateBurnTick -= Mathf.Min(time, enemy.PirateBurnTime);
                enemy.PirateBurnTime = Mathf.Max(0, enemy.PirateBurnTime - time);
                while (enemy.PirateBurnTick <= .0001f)
                {
                    Hurt(enemy, 4 + 4 * enemy.PirateBurnLevel);
                    enemy.PirateBurnTick += 1;
                }
            }
            if (enemy.Hp <= 0) return;
            if (enemy.Frostfire > 0)
            {
                enemy.FrostfireTick -= Mathf.Min(time, enemy.Frostfire);
                enemy.Frostfire = Mathf.Max(0, enemy.Frostfire - time);
                while (enemy.FrostfireTick <= .0001f)
                {
                    Hurt(enemy, 11);
                    enemy.FrostfireTick += 1;
                }
            }
            if (enemy.Burn <= 0) return;
            enemy.BurnTick -= Mathf.Min(time, enemy.Burn);
            enemy.Burn = Mathf.Max(0, enemy.Burn - time);
            while (enemy.BurnTick <= .0001f)
            {
                Hurt(enemy, enemy.Hp * .02f);
                enemy.BurnTick += 1;
            }
        }

        private static void Hit(Enemy enemy,Effect cast,float damage)
        {
            if(!enemy.Alive || !enemy.Actor || (enemy.Actor.Ability && enemy.Actor.Ability.BlocksDamage))return;
            if(enemy.Actor.definition.name=="Heavy")
                damage*=cast.Hero==Hero.Rapid?RapidVsArmor:cast.Hero==Hero.Area?AreaVsArmor:1;
            Hurt(enemy,damage);
            if(cast.Hero!=Hero.Stun || !enemy.Alive)return;
            // Refresh a single mark. Repeated hits never multiply the bonus.
            enemy.Exposed=1.6f;
            enemy.Slow=Mathf.Max(enemy.Slow,enemy.Kind==EnemyKind.Boss?.35f:1.4f);
        }
        private static void Hurt(Enemy enemy, float damage)
        {
            if (enemy.Actor && !enemy.Actor.Finished) enemy.Actor.Damage(damage*(enemy.Exposed>0?Exposure:1f));
        }

        private static void Stun(Enemy enemy, float duration) =>
            enemy.Stun = Mathf.Max(enemy.Stun, enemy.Kind == EnemyKind.Boss ? duration * .2f : duration);

    }
}
