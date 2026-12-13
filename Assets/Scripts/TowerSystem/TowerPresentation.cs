using System;
using UnityEngine;
using TeamGame.Maps;

namespace TeamGame.TowerDefense
{
    internal sealed class TowerPresentation : IDisposable
    {
        internal static readonly string[][] HeroNames =
        {
            new[] { "Наруто", "Саске", "Какаши" },
            new[] { "Ичиго", "Рукия", "Урю" },
            new[] { "Луффи", "Санджи", "Зоро" }
        };
        private readonly Texture2D[] unitSheets = new Texture2D[7];
        private int world;
        private float animationTime;
        private enum LeafFx { AirBurst, Shuriken, ShurikenImpact, Charge, Chidori, Kirin, Amaterasu, Flame, Stun, Frostfire, IfritFireRing }

        private const float ShurikenRelease = .42f;
        private const int GestureFrames = 8;
        private readonly Texture2D[] gestureSheets = new Texture2D[3];

        private static readonly int[] LeafFxFrames = { 17, 8, 12, 13, 14, 18, 14, 16, 16, 16, 8 };
        private enum SoulFx { CeroBeam, Getsuga, BlackGetsuga, IceBlade, QuincyArrow, QuincyImpact, IcePillar }
        private readonly Texture2D[] soulFxSheets = new Texture2D[7];
        private AudioClip ceroClip;
        private Texture2D soulForms;
        private Texture2D soulAttackPoses;
        private Texture2D pirateForms;
        private Texture2D pirateAttackPoses;
        private Texture2D kongStrike;
        private Texture2D kingStrike;
        private Texture2D kingDragon;
        private Texture2D ifritRingKick;
        private readonly Texture2D[] leafFxSheets = new Texture2D[LeafFxFrames.Length];

        private static readonly Color[] HeroColors = { new(1f, .67f, .22f), new(.92f, .46f, .74f), new(.48f, .86f, 1f) };
        private static readonly Color Ink = new(.07f, .09f, .13f, .97f);
        private static readonly Color Muted = new(.74f, .78f, .84f);
        private static readonly Color Gold = new(1f, .77f, .35f);

        private float WorldPixels { get; set; }
        private Func<Vector2, Vector2> project;
        private readonly AudioSource source;
        private readonly AudioClip hitClip;
        private readonly AudioClip specialClip;
        private readonly Texture2D ring,rangeDashes;

        internal TowerPresentation(MapTheme theme, AudioSource source)
        {
            this.source = source;
            world = theme == MapTheme.LeafVillage ? 0 : theme == MapTheme.SoulCity ? 1 : 2;
            for (int i = 0; i < unitSheets.Length; i++)
                unitSheets[i] = Resources.Load<Texture2D>("Units/" + theme + "_" + i);
            if (world == 1)
            {
                soulForms = Resources.Load<Texture2D>("Units/SoulForms");
                soulAttackPoses = Resources.Load<Texture2D>("Units/SoulAttackPoses");
                ceroClip = Resources.Load<AudioClip>("SoulSocietyAudio/CeroOriginal");
                if (!ceroClip) ceroClip = Resources.Load<AudioClip>("SoulSocietyAudio/Cero");
                for (int i = 0; i < soulFxSheets.Length; i++)
                    soulFxSheets[i] = Resources.Load<Texture2D>("SoulSocietyFx/" + (SoulFx)i);
            }
            if (world == 2)
            {
                pirateForms = Resources.Load<Texture2D>("Units/PirateForms");
                pirateAttackPoses = Resources.Load<Texture2D>("Units/PirateAttackPoses");
                kongStrike = Resources.Load<Texture2D>("Units/KongStrike");
                kingStrike = Resources.Load<Texture2D>("Units/KingStrike");
                kingDragon = Resources.Load<Texture2D>("Units/KingDragon");
                ifritRingKick = Resources.Load<Texture2D>("Units/IfritRingKick");
            }

            for (int i = 0; i < leafFxSheets.Length; i++)
                leafFxSheets[i] = Resources.Load<Texture2D>("LeafVillageFx/" + (LeafFx)i);
            if (world == 0)
            {
                gestureSheets[0] = Resources.Load<Texture2D>("LeafVillageArms/Rasenshuriken");
                gestureSheets[1] = Resources.Load<Texture2D>("LeafVillageArms/Kirin");
                gestureSheets[2] = Resources.Load<Texture2D>("LeafVillageArms/KakashiChidori");
            }
            ring = MakeRing();rangeDashes=MakeRange();
            hitClip = MakeSound("Tower hit", .085f, 430);
            specialClip = MakeSound("Tower special", .28f, 265);
        }

        internal void Play(bool special, AttackKind? attack, float volume)
        {
            source.PlayOneShot(attack == AttackKind.Cero && ceroClip ? ceroClip : special ? specialClip : hitClip,
                volume * (special ? .75f : .32f));
        }

        internal void Draw(PrototypeGame game, TowerCombat combat, Func<Vector2, Vector2> screenPoint, float time)
        {
            if (Event.current.type != EventType.Repaint) return;
            project = screenPoint;
            WorldPixels = (Point(Vector2.right) - Point(Vector2.zero)).magnitude;
            animationTime = time;
            foreach (TowerCombat.Effect effect in combat.Effects)
            {
                if (world == 2) DrawPirateAttack(effect);
                else if (world == 1) DrawSoulAttack(effect);
                else DrawLeafAttack(effect);
            }
            foreach (var enemy in combat.Targets)
            {
                if (!enemy.Alive) continue;
                Vector2 position = Point(enemy.Position);
                float frame = Mathf.Repeat(time, 1);
                if (enemy.Burn > 0 || enemy.Frostfire > 0 || enemy.PirateBurnTime > 0)
                {
                    bool blue = enemy.Frostfire > 0 || enemy.PirateBurnLevel == 3;
                    DrawLeafFx(blue ? LeafFx.Frostfire : LeafFx.Flame, position + Vector2.down * 7, 47, frame);
                }
                if(enemy.Exposed>0){
                    var marker=position+Vector2.down*14;
                    var prev=GUI.color;
                    GUI.color=new Color(1,.82f,.21f,Mathf.Min(1,enemy.Exposed*4));
                    GUI.DrawTexture(Around(marker,16,4),Texture2D.whiteTexture);
                    GUI.DrawTexture(Around(marker+Vector2.up*4,10,4),Texture2D.whiteTexture);
                    GUI.DrawTexture(Around(marker+Vector2.up*8,4,4),Texture2D.whiteTexture);
                    GUI.color=prev;
                }
                if (enemy.Stun > 0)
                    DrawLeafFx(LeafFx.Stun, position + Vector2.down * 48, 45, frame);
            }
            foreach (PrototypeTower owner in game.Towers)
            {
                if (!owner) continue;
                var tower = owner.Combat;
                Vector2 center = Point(owner.transform.position);
                var tint=Tint(world,(int)tower.Kind);
                bool focus=owner==game.FocusedTower;
                tint.a=focus?1f:game.FocusedTower?.18f:.68f;
                float diameter=WorldPixels*tower.Range*512f/251f;
                var before=GUI.color;
                GUI.color=tint;
                GUI.DrawTexture(Around(center,diameter,diameter),rangeDashes);
                GUI.color=before;
                tint.a=.95f;DrawRing(center,30,tint);
                if (world == 2 && pirateForms) DrawEvolvingForm(tower, center, owner.PadIndex, pirateForms, pirateAttackPoses);
                else if (world == 1 && soulForms) DrawEvolvingForm(tower, center, owner.PadIndex, soulForms, soulAttackPoses);
                else DrawLeafTower(tower, center + Vector2.down * 19, 72, owner.PadIndex);
            }
        }

        internal void DrawPortrait(Rect rect, int kind)
        {
            Vector2 center = rect.center;
            Texture2D sheet = world == 2 ? pirateForms : world == 1 ? soulForms : null;
            if (sheet) GUI.DrawTextureWithTexCoords(rect, sheet, new Rect(0, (2-kind)/3f, 1f/3f, 1f/3f));
            else DrawUnit(center, rect.width, kind, 0, false, Color.white);
        }

        private Vector2 Point(Vector2 worldPosition) => project(worldPosition);

        public void Dispose()
        {
            UnityEngine.Object.Destroy(hitClip);
            UnityEngine.Object.Destroy(specialClip);
            UnityEngine.Object.Destroy(ring);UnityEngine.Object.Destroy(rangeDashes);
        }
        internal static string AttackName(AttackKind attack) => attack switch
        {
            AttackKind.AirFist => "Air Fist",
            AttackKind.Getsuga => "Getsuga Tensho",
            AttackKind.BlackGetsuga => "Black Getsuga",
            AttackKind.Cero => "Cero",
            AttackKind.Sokatsui => "Hado 33",
            AttackKind.Tsukishiro => "Tsukishiro",
            AttackKind.Hakuren => "Hakuren",
            AttackKind.Shirafune => "Shirafune",
            AttackKind.Juhaku => "Juhaku",
            AttackKind.HakkaNoTogame => "Hakka no Togame",
            AttackKind.Kojaku => "Kojaku",
            AttackKind.SanreiKojaku => "Sanrei Kojaku",
            AttackKind.LetztStil => "Letzt Stil",
            AttackKind.Pistol => "Gum-Gum Pistol",
            AttackKind.KongGun => "Kong Gun",
            AttackKind.LightningThrow => "Lightning Throw",
            AttackKind.PartyTable => "Party Table Kick",
            AttackKind.DiableJambe => "Diable Jambe",
            AttackKind.IfritJambe => "Ifrit: Fire Ring",
            AttackKind.Onigiri => "Onigiri",
            AttackKind.PurgatoryOnigiri => "Purgatory Onigiri",
            AttackKind.KingOfHell => "King of Hell",
            AttackKind.Rasenshuriken => "Rasenshuriken",
            AttackKind.Kirin => "Kirin",
            AttackKind.Amaterasu => "Amaterasu",
            _ => "Chidori"
        };

        private void DrawLeafTower(TowerCombat.Tower tower, Vector2 center, float size, int index)
        {
            if (tower.AttackPose > 0 && DrawAttackGesture(tower, center, size)) return;

            float idle = animationTime * 5 + index * .9f;
            int frame = Mathf.FloorToInt(idle) % 4;
            float angle = 0;
            if (tower.AttackPose > 0)
            {
                float progress = 1 - tower.AttackPose / tower.PoseDuration;
                float impactAt = (tower.PoseDuration - .14f) / tower.PoseDuration;
                float strike = Mathf.Clamp01(Mathf.Min((progress - impactAt + .22f) / .22f, (1 - progress) / (1 - impactAt)));
                float direction = tower.FacingLeft ? -1 : 1;
                frame = 8 + Mathf.Min(3, (int)(progress * 4));
                if (tower.PoseAttack is AttackKind.Kirin or AttackKind.Amaterasu)
                {
                    center.y -= strike * 3;
                    angle = -direction * strike * 7;
                }
                else
                {
                    center.x += direction * strike * (tower.PoseAttack == AttackKind.Rasenshuriken ? 7 : 15);
                    angle = direction * strike * 12;
                }
            }
            else
            {
                center.y += Mathf.Sin(idle) * 1.2f;
            }

            Matrix4x4 matrix = GUI.matrix;
            RotateInHud(angle, center + Vector2.up * (size * .35f));
            DrawUnit(center, size, (int)tower.Kind, frame, tower.FacingLeft, Color.white);
            GUI.matrix = matrix;
        }

        private bool DrawAttackGesture(TowerCombat.Tower tower, Vector2 center, float size)
        {
            int gesture = tower.PoseAttack switch
            {
                AttackKind.Rasenshuriken => 0,
                AttackKind.Kirin => 1,
                AttackKind.KakashiChidori => 2,
                _ => -1
            };
            if (gesture < 0 || gestureSheets[gesture] == null) return false;

            float elapsed = tower.PoseDuration - tower.AttackPose;
            float windup = tower.PoseDuration - .14f;
            int frame;
            if (elapsed >= windup)
            {
                frame = tower.AttackPose > .075f ? 6 : 7;
            }
            else if (tower.PoseAttack == AttackKind.Rasenshuriken)
            {
                float phase = elapsed / windup;
                frame = phase < ShurikenRelease
                    ? Mathf.Min(2, (int)(phase / ShurikenRelease * 3))
                    : 3 + Mathf.Min(2, (int)((phase - ShurikenRelease) / (1 - ShurikenRelease) * 3));
            }
            else
            {
                frame = Mathf.Min(5, (int)(elapsed / windup * 6));
            }

            DrawUnit(center, size, (int)tower.Kind, 0, tower.FacingLeft, Color.white);
            const float frameWidth = 1f / GestureFrames;
            float x = (frame + (tower.FacingLeft ? 1 : 0)) * frameWidth;
            GUI.DrawTextureWithTexCoords(Around(center, size, size), gestureSheets[gesture],
                new Rect(x, 0, tower.FacingLeft ? -frameWidth : frameWidth, 1));
            return true;
        }

        private void DrawEvolvingForm(TowerCombat.Tower tower, Vector2 position, int index,
            Texture2D idleSheet, Texture2D attackSheet)
        {
            float facing = tower.FacingLeft ? -1 : 1;
            int displayedLevel = tower.EvolutionTime > 0 ? tower.EvolutionFrom : tower.Level;
            Vector2 center = position + new Vector2(0, -19 + Mathf.Sin(animationTime * 5 + index) * .9f);
            if (world == 2 && tower.Kind == Hero.Rapid && displayedLevel > 1 && tower.AttackPose <= 0 && tower.EvolutionTime <= 0)
            {
                float bounce = Mathf.Abs(Mathf.Sin((animationTime * (displayedLevel == 2 ? 7f : 9f)) + index));
                center.y -= bounce * (displayedLevel == 2 ? 10 : 13);
            }
            if (tower.EvolutionTime > 0 && tower.AttackPose <= 0)
            {
                float phase = 1 - tower.EvolutionTime / TowerCombat.SoulEvolutionDuration;
                Color aura = HeroColors[(int)tower.Kind];
                float pulse = Mathf.Sin(phase * Mathf.PI);
                DrawRing(position + Vector2.down * 8, 18 + 28 * phase, new Color(aura.r, aura.g, aura.b, pulse * .8f));
                DrawSoulCell(tower, phase < .5f ? displayedLevel : tower.Level, center, facing,
                    75 + pulse * 8, Color.Lerp(Color.white, aura, pulse * .58f), idleSheet);
                DrawLeafFx(LeafFx.Charge, center + Vector2.up * 10, 86, phase, tint: new Color(aura.r, aura.g, aura.b, pulse));
                return;
            }

            if (tower.AttackPose <= 0)
            {
                DrawSoulCell(tower, displayedLevel, center, facing, 75, Color.white, idleSheet);
                return;
            }

            float preparation = Mathf.Clamp01((tower.PoseDuration - tower.AttackPose) / (tower.PoseDuration - tower.PoseRecovery));
            float release = 1 - Mathf.Clamp01(tower.AttackPose / tower.PoseRecovery);
            if (world == 2 && DrawPirateFinisherPose(tower, center, facing, preparation, release, attackSheet)) return;
            bool attackKeyPose = attackSheet != null && preparation >= .18f && release < .94f;
            float lunge = attackKeyPose ? Mathf.Sin(preparation * Mathf.PI * .5f) * (1 - release) : 0;
            float shift = tower.PoseAttack == AttackKind.Cero ? 4 : 6;
            center.x += facing * lunge * shift;
            DrawSoulCell(tower, displayedLevel, center, facing, 75, Color.white,
                attackKeyPose ? attackSheet : idleSheet);
        }

        private void DrawSoulCell(TowerCombat.Tower tower, int level, Vector2 center,
            float facing, float size, Color tint, Texture2D sheet)
        {
            const float cell = 1f / 3f;
            float border = .5f / sheet.width;
            float sampleWidth = cell - 2 * border;
            float u = (level - 1) * cell + border + (tower.FacingLeft ? sampleWidth : 0);
            float v = (2 - (int)tower.Kind) * cell + border;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(Around(center, size, size), sheet, new Rect(u, v, sampleWidth * facing, sampleWidth));
            GUI.color = Color.white;
        }

        private bool DrawPirateFinisherPose(TowerCombat.Tower tower, Vector2 home, float facing,
            float preparation, float release, Texture2D attackSheet)
        {
            if (tower.PoseAttack == AttackKind.IfritJambe && ifritRingKick != null &&
                preparation >= .24f && release < .8f)
            {
                const float height = 88;
                float width = height * ifritRingKick.width / ifritRingKick.height;
                DrawFinisherSprite(ifritRingKick, home + Vector2.down * (14 + 5 * (1 - release)), width, facing);
                return true;
            }

            if (tower.PoseAttack == AttackKind.KingOfHell && kingStrike != null)
            {
                float advance = Mathf.Sin(Mathf.PI * Mathf.Clamp01((preparation + .33f * release) / 1.33f));
                DrawFinisherSprite(kingStrike, home + Vector2.right * (facing * advance * 12), 95, facing);
                return true;
            }

            if (tower.PoseTarget == null) return false;
            Vector2 target = Point(tower.PoseTarget.Position);
            if (tower.PoseAttack == AttackKind.KongGun && kongStrike != null && preparation >= .52f)
            {
                Vector2 direction = (target - home).normalized;
                Vector2 contact = target - direction * 29 + Vector2.down * 7;
                float drive = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.52f, .96f, preparation));
                Vector2 center = Vector2.Lerp(home, contact, drive * (1 - Mathf.SmoothStep(0, 1, release)));
                DrawFinisherSprite(kongStrike, center, 100, facing);
                return true;
            }

            if (tower.PoseAttack == AttackKind.LightningThrow && attackSheet != null && preparation >= .28f)
            {
                Vector2 airborne = LightningPosition(target, facing);
                if (preparation < .40f)
                    DrawLeafFx(LeafFx.Charge, home, 45, Mathf.InverseLerp(.28f, .40f, preparation), tint: Color.white);
                if (release >= .78f)
                    DrawLeafFx(LeafFx.Charge, home, 48, Mathf.InverseLerp(.78f, 1f, release), tint: Color.white);
                Vector2 center = release < .78f ? airborne : home;
                DrawSoulCell(tower, 3, center, facing, 83, Color.white, attackSheet);
                return true;
            }
            return false;
        }

        private static Vector2 LightningPosition(Vector2 target, float facing) =>
            new(target.x - facing * 21, Mathf.Max(78, target.y - 95));

        private static void DrawFinisherSprite(Texture2D texture, Vector2 center, float width, float facing, float alpha = 1)
        {
            float height = width * texture.height / texture.width;
            GUI.color = new Color(1, 1, 1, alpha);
            GUI.DrawTextureWithTexCoords(Around(center, width, height), texture,
                new Rect(facing < 0 ? 1 : 0, 0, facing, 1));
            GUI.color = Color.white;
        }

        private void DrawPirateAttack(TowerCombat.Effect effect)
        {
            float phase = 1 - Mathf.Clamp01(effect.Time / effect.Duration);
            Vector2 origin = Point(effect.From) + Vector2.down * 19;
            Vector2 target = Point(effect.Target != null ? effect.Target.Position : effect.To);
            Vector2 delta = target - origin;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            bool casting = effect.Target != null;
            float facing = target.x < origin.x ? -1 : 1;
            Color ember = new(1f, .46f, .12f);
            Color green = new(.53f, 1f, .6f);
            Color gold = new(1f, .85f, .28f);
            if (casting)
            {
                switch (effect.Attack)
                {
                    case AttackKind.KongGun:
                        DrawLeafFx(LeafFx.Charge, origin - delta.normalized * 8, 22 + phase * 34, phase, tint: ember);
                        break;
                    case AttackKind.LightningThrow:
                        if (phase < .28f) break;
                        Vector2 hand = LightningPosition(target, facing) + new Vector2(facing * 13, -8);
                        float flight = Mathf.InverseLerp(.63f, 1f, phase);
                        Vector2 bolt = Vector2.Lerp(hand, target, flight);
                        Vector2 fall = target - hand;
                        DrawLeafFx(LeafFx.Chidori, bolt, 56, phase, Mathf.Atan2(fall.y, fall.x) * Mathf.Rad2Deg, 38, gold);
                        break;
                    case AttackKind.KingOfHell:
                        if (phase >= .43f) DrawKingDragons(origin, target, Mathf.InverseLerp(.43f, 1f, phase));
                        break;
                    case AttackKind.DiableJambe:
                        DrawLeafFx(LeafFx.Flame, origin + Vector2.up * 19, 44, phase, tint: ember);
                        break;
                    case AttackKind.IfritJambe:
                        Vector2 boot = origin + new Vector2(facing * 9, -25);
                        if (phase < .38f)
                        {
                            DrawLeafFx(LeafFx.Frostfire, boot, 32, phase / .38f);
                            break;
                        }
                        float flightRing = Mathf.InverseLerp(.38f, 1, phase);
                        Vector2 centerRing = Vector2.Lerp(boot, target, flightRing);
                        centerRing.y -= Mathf.Sin(flightRing * Mathf.PI) * 18;
                        DrawLeafFx(LeafFx.IfritFireRing, centerRing, Mathf.Lerp(39, 74, flightRing),
                            Mathf.Repeat(phase * 2.2f, 1), angle * .35f, Mathf.Lerp(28, 63, flightRing));
                        break;
                }
                return;
            }

            switch (effect.Attack)
            {
                case AttackKind.KongGun:
                    DrawLeafFx(LeafFx.AirBurst, target, 102, phase, angle, tint: ember);
                    break;
                case AttackKind.Pistol:
                    float reach = 1 - phase * .5f;
                    Vector2 shoulder = origin + new Vector2(facing * 8, -3);
                    Vector2 fist = Vector2.Lerp(shoulder, target, reach);
                    DrawRubberArm(shoulder, fist, new Color(.96f, .67f, .46f), 7);
                    Fill(Around(fist, 14, 12), new Color(1f, .73f, .52f));
                    DrawLeafFx(LeafFx.AirBurst, target, 64, phase, angle);
                    break;
                case AttackKind.LightningThrow:
                    DrawLeafFx(LeafFx.Kirin, target + Vector2.down * 40, 94, phase, tint: gold);
                    break;
                case AttackKind.PartyTable:
                case AttackKind.DiableJambe:
                    DrawLeafFx(LeafFx.AirBurst, target, 83, phase, angle, tint: ember);
                    break;
                case AttackKind.IfritJambe:
                    float diameter = TowerCombat.PirateAreaRadius(effect.Attack) * WorldPixels * 2;
                    DrawLeafFx(LeafFx.IfritFireRing, target, Mathf.Lerp(74, diameter, phase), phase,
                        height: Mathf.Lerp(63, diameter, phase), tint: new Color(1f, 1f, 1f, 1f - phase));
                    break;
                case AttackKind.KingOfHell:
                    DrawKingDragons(origin, target, 1, 1 - phase);
                    DrawSwordArc(target, 48, phase, angle, green);
                    break;
                default:
                    DrawSwordArc(target, 31, phase, angle, Color.white);
                    if (effect.Attack != AttackKind.Onigiri)
                        DrawSwordArc(target, 32, phase, angle + 28, green);
                    break;
            }

            float radius = TowerCombat.PirateAreaRadius(effect.Attack);
            if (radius > 0 && effect.Attack != AttackKind.IfritJambe)
                DrawRing(target, radius * WorldPixels, new Color(1f, .79f, .43f, .24f * (1 - phase)));
        }

        private void DrawKingDragons(Vector2 from, Vector2 to, float progress, float alpha = 1)
        {
            if (kingDragon == null) return;
            Vector2 delta = to - from;
            float facing = delta.x < 0 ? -1 : 1;
            Vector2 outward = Vector2.Perpendicular(delta.normalized);
            for (int lane = -1; lane <= 1; lane++)
            {
                float stride = Mathf.Clamp01(progress - Mathf.Abs(lane) * .12f);
                float curve = Mathf.Sin(stride * Mathf.PI) * 22;
                Vector2 position = Vector2.Lerp(from, to, stride) + outward * (curve * lane + 6 * lane);
                float size = lane == 0 ? 83 : 62;
                DrawFinisherSprite(kingDragon, position, size, facing, alpha * (lane == 0 ? 1 : .72f));
            }
        }

        private static void DrawSwordArc(Vector2 target, float radius, float phase, float angle, Color color)
        {
            color.a = 1 - phase;
            float width = radius + phase * 10;
            Matrix4x4 matrix = GUI.matrix;
            RotateInHud(angle, target);
            Vector2 previous = target + new Vector2(-width * .48f, -radius * .91f);
            for (int i = 1; i <= 8; i++)
            {
                float t = i / 8f * Mathf.PI;
                Vector2 point = target + new Vector2(Mathf.Sin(t) * width * .59f - width * .48f, -Mathf.Cos(t) * radius * .91f);
                DrawLine(previous, point, color);
                previous = point;
            }
            GUI.matrix = matrix;
        }

        private static void DrawRubberArm(Vector2 from, Vector2 to, Color color, float thickness)
        {
            Vector2 delta = to - from;
            Matrix4x4 matrix = GUI.matrix;
            RotateInHud(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, from);
            Fill(new Rect(from.x, from.y - (thickness + 2) * .5f, delta.magnitude, thickness + 2), Ink);
            Fill(new Rect(from.x, from.y - thickness * .5f, delta.magnitude, thickness), color);
            GUI.matrix = matrix;
        }

        private void DrawSoulAttack(TowerCombat.Effect effect)
        {
            float phase = 1 - Mathf.Clamp01(effect.Time / effect.Duration);
            Vector2 origin = Point(effect.From);
            Vector2 from = origin + Vector2.down * 20;
            Vector2 to = Point(effect.Target != null ? effect.Target.Position : effect.To);
            Vector2 delta = to - from;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            Color ice = new(.56f, .9f, 1f);
            Color crimson = new(1f, .21f, .32f);
            bool quincy = effect.Attack is AttackKind.Kojaku or AttackKind.SanreiKojaku or AttackKind.LetztStil;

            if (effect.Target != null)
            {
                if (quincy)
                {
                    float launch = effect.Attack == AttackKind.LetztStil ? .58f : .4f;
                    if (phase >= launch)
                    {
                        float flight = (phase - launch) / (1 - launch);
                        DrawSoulSprite(SoulFx.QuincyArrow, Vector2.Lerp(from, to, flight),
                            effect.Attack == AttackKind.LetztStil ? 83 : 52, 30, flight, angle);
                    }
                    else
                    {
                        DrawSoulSprite(SoulFx.QuincyImpact, from, 22, 22, phase / launch);
                    }
                }
                else if (effect.Attack == AttackKind.Cero)
                {
                    float size = Mathf.Lerp(5, 25, phase);
                    Vector2 charge = origin + new Vector2(to.x < origin.x ? -14 : 14, -30);
                    DrawLeafFx(LeafFx.Charge, charge, size * 1.8f, phase, tint: crimson);
                }
                else if (effect.Attack is AttackKind.Getsuga or AttackKind.BlackGetsuga)
                {
                    if (phase >= .3f)
                    {
                        float flight = (phase - .3f) / .7f;
                        DrawSoulSprite(effect.Attack == AttackKind.BlackGetsuga ? SoulFx.BlackGetsuga : SoulFx.Getsuga,
                            Vector2.Lerp(from, to, flight), 62, 58, flight, angle);
                    }
                }
                else if (effect.Attack is AttackKind.Tsukishiro or AttackKind.Hakuren or AttackKind.Shirafune or AttackKind.Juhaku)
                {
                    DrawSoulSprite(SoulFx.IceBlade, from + delta.normalized * 19, 52, 48, phase, angle);
                }
                else if (effect.Attack is AttackKind.HakkaNoTogame or AttackKind.Sokatsui)
                {
                    DrawLeafFx(LeafFx.Charge, from, 48, phase, tint: ice);
                }
                return;
            }

            if (quincy)
            {
                DrawSoulSprite(SoulFx.QuincyImpact, to, 46, 46, phase);
                return;
            }

            float radius = TowerCombat.SoulAreaRadius(effect.Attack);
            if (radius > 0)
            {
                Color edge = effect.Attack == AttackKind.BlackGetsuga ? crimson : ice;
                edge.a = (1 - phase) * .28f;
                DrawRing(to, radius * WorldPixels, edge);
            }

            switch (effect.Attack)
            {
                case AttackKind.Cero:
                    Vector2 muzzle = origin + new Vector2(to.x < origin.x ? -14 : 14, -30);
                    Vector2 beam = to - muzzle;
                    float beamAngle = Mathf.Atan2(beam.y, beam.x) * Mathf.Rad2Deg;
                    float height = TowerCombat.CeroHalfWidth * WorldPixels * 4.25f;
                    DrawSoulSprite(SoulFx.CeroBeam, (muzzle + to) * .5f,
                        Mathf.Max(1, beam.magnitude), height, phase, beamAngle);
                    break;
                case AttackKind.BlackGetsuga:
                case AttackKind.Getsuga:
                    DrawSoulSprite(effect.Attack == AttackKind.BlackGetsuga ? SoulFx.BlackGetsuga : SoulFx.Getsuga,
                        to, 84, 74, phase, angle);
                    break;
                case AttackKind.HakkaNoTogame:
                    DrawLeafFx(LeafFx.Amaterasu, to, 102, phase, tint: ice);
                    DrawLeafFx(LeafFx.Charge, to, 115, phase, tint: ice);
                    break;
                case AttackKind.Tsukishiro:
                case AttackKind.Juhaku:
                    DrawSoulSprite(SoulFx.IcePillar, to + Vector2.down * 24, 66, 78, phase);
                    break;
                case AttackKind.Hakuren:
                    DrawSoulSprite(SoulFx.IceBlade, to, 104, 85, phase, angle);
                    break;
                case AttackKind.Shirafune:
                    DrawSoulSprite(SoulFx.IceBlade, Vector2.Lerp(from, to, .63f), Mathf.Max(54, delta.magnitude), 44, phase, angle);
                    break;
                default:
                    DrawLeafFx(LeafFx.AirBurst, to, 82, phase, angle, tint: ice);
                    break;
            }
        }

        private void DrawSoulSprite(SoulFx effect, Vector2 position, float width, float height, float progress, float angle = 0)
        {
            Texture2D sheet = soulFxSheets[(int)effect];
            if (sheet == null) return;
            const int frameCount = 8;
            int frame = Mathf.Min(frameCount - 1, Mathf.FloorToInt(Mathf.Clamp01(progress) * frameCount));
            Matrix4x4 matrix = GUI.matrix;
            if (angle != 0) RotateInHud(angle, position);
            GUI.DrawTextureWithTexCoords(Around(position, width, height), sheet,
                new Rect(frame / (float)frameCount, 0, 1f / frameCount, 1));
            GUI.matrix = matrix;
        }

        private void DrawLeafAttack(TowerCombat.Effect effect)
        {
            float progress = 1 - Mathf.Clamp01(effect.Time / effect.Duration);
            Vector2 from = Point(effect.From) + Vector2.down * 9;
            Vector2 to = Point(effect.Target != null ? effect.Target.Position : effect.To);
            Vector2 delta = to - from;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            bool windingUp = effect.Target != null;

            switch (effect.Attack)
            {
                case AttackKind.AirFist:
                    if (!windingUp) DrawLeafFx(LeafFx.AirBurst, to, 92, progress, angle);
                    break;
                case AttackKind.Rasenshuriken:
                    if (windingUp)
                    {
                        float direction = to.x < from.x ? -1 : 1;
                        Vector2 hand = Point(effect.From) + new Vector2(direction * 18, -27);
                        float flight = Mathf.Clamp01((progress - ShurikenRelease) / (1 - ShurikenRelease));
                        float frame = Mathf.Repeat(progress * 1.9f, 1);
                        float width = Mathf.Lerp(25, 57, Mathf.Clamp01(progress / ShurikenRelease));
                        DrawLeafFx(LeafFx.Shuriken, Vector2.Lerp(hand, to, flight), width, frame, angle);
                    }
                    else DrawLeafFx(LeafFx.ShurikenImpact, to, 67, progress);
                    break;
                case AttackKind.Kirin:
                    if (windingUp)
                        DrawRing(to, 13 + progress * 15, new Color(.43f, .66f, 1f, .35f + progress * .3f));
                    else
                        DrawLeafFx(LeafFx.Kirin, to + Vector2.down * 64, 132, progress);
                    break;
                case AttackKind.Amaterasu:
                    if (!windingUp) DrawLeafFx(LeafFx.Amaterasu, to, 79, progress);
                    break;
                case AttackKind.KakashiChidori:
                    Vector2 palm = Point(effect.From) + new Vector2(to.x < from.x ? -17 : 17, -25);
                    if (windingUp)
                    {
                        if (progress >= .58f) DrawLeafFx(LeafFx.Charge, palm, 52, (progress - .58f) / .42f);
                    }
                    else
                    {
                        Vector2 discharge = to - palm;
                        float aim = Mathf.Atan2(discharge.y, discharge.x) * Mathf.Rad2Deg;
                        DrawLeafFx(LeafFx.Chidori, (palm + to) * .5f, Mathf.Max(65, discharge.magnitude * 1.19f), progress, aim, 54);
                    }
                    break;
                default:
                    if (windingUp)
                        DrawLeafFx(LeafFx.Charge, from + delta.normalized * 14, 53, progress);
                    else
                        DrawLeafFx(LeafFx.Chidori, (from + to) * .5f, Mathf.Max(65, delta.magnitude * 1.19f), progress, angle, 54);
                    break;
            }
        }

        private void DrawLeafFx(LeafFx effect, Vector2 center, float width, float progress, float angle = 0, float height = 0, Color? tint = null)
        {
            int index = (int)effect;
            Texture2D texture = leafFxSheets[index];
            if (texture == null) return;

            int frames = LeafFxFrames[index];
            int frame = Mathf.Min(frames - 1, Mathf.FloorToInt(Mathf.Clamp01(progress) * frames));
            if (height <= 0) height = width * texture.height * frames / texture.width;
            Matrix4x4 matrix = GUI.matrix;
            if (angle != 0) RotateInHud(angle, center);
            GUI.color = tint ?? Color.white;
            GUI.DrawTextureWithTexCoords(Around(center, width, height), texture, new Rect(frame / (float)frames, 0, 1f / frames, 1));
            GUI.color = Color.white;
            GUI.matrix = matrix;
        }


        private void DrawUnit(Vector2 position, float size, int unit, int frame, bool facingLeft, Color tint)
        {
            Texture2D sheet = unitSheets[unit];
            if (sheet == null) return;
            const float frameWidth = 1f / 12f;
            float x = (frame + (facingLeft ? 1 : 0)) * frameWidth;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(Around(position, size, size), sheet,
                new Rect(x, 0, facingLeft ? -frameWidth : frameWidth, 1));
            GUI.color = Color.white;
        }

        private static Rect Around(Vector2 point, float width, float height) =>
            new(point.x - width / 2, point.y - height / 2, width, height);

        private static void Fill(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        private void DrawRing(Vector2 center, float radius, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(Around(center, radius * 2, radius * 2), ring);
            GUI.color = Color.white;
        }

        private static void RotateInHud(float angle, Vector2 pivot)
        {
            Vector3 offset = new Vector3(pivot.x, pivot.y, 0);
            GUI.matrix = GUI.matrix * Matrix4x4.Translate(offset) *
                Matrix4x4.Rotate(Quaternion.Euler(0, 0, angle)) * Matrix4x4.Translate(-offset);
        }

        private static void DrawLine(Vector2 from, Vector2 to, Color color)
        {
            Vector2 delta = to - from;
            Matrix4x4 previous = GUI.matrix;
            RotateInHud(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, from);
            Fill(new Rect(from.x, from.y - 1, delta.magnitude, 3), color);
            GUI.matrix = previous;
        }

        static readonly Color32[] palette={
            new Color32(255,142,15,255),new Color32(151,65,255,255),new Color32(22,200,250,255),
            new Color32(250,60,34,255),new Color32(112,238,255,255),new Color32(49,97,248,255),
            new Color32(245,36,93,255),new Color32(255,205,26,255),new Color32(34,218,107,255)};
        internal static Color Tint(int world,int kind)=>palette[world*3+kind];
        private static Texture2D MakeRange()
        {
            const int size=512;
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float dx=x-255.5f,dy=y-255.5f;
                float d=Mathf.Abs(Mathf.Sqrt(dx*dx+dy*dy)-251);
                if(d>4.5f)continue;
                float phase=Mathf.Repeat(Mathf.Atan2(dy,dx)*56/(2*Mathf.PI),1);
                if(phase<.64f)pixels[y*size+x]=d>2.65f?new Color32(24,15,35,185):new Color32(255,255,255,255);
            }
            tex.SetPixels32(pixels);tex.Apply(false,true);return tex;
        }
        private static Texture2D MakeRing()
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = new Vector2(x - 63.5f, y - 63.5f).magnitude;
                byte alpha = distance > 62 ? (byte)0 : distance > 59.5f ? (byte)255 : (byte)28;
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        private static AudioClip MakeSound(string soundName, float duration, float frequency)
        {
            const int rate = 22050;
            var samples = new float[Mathf.RoundToInt(duration * rate)];
            for (int i = 0; i < samples.Length; i++)
            {
                float progress = i / (float)samples.Length;
                float envelope = Mathf.Min(1, i / 55f) * (1 - progress) * (1 - progress);
                float phase = Mathf.PI * 2 * frequency * (i / (float)rate) * (1 - .35f * progress);
                samples[i] = envelope * (.65f * Mathf.Sin(phase) + .2f * Mathf.Sin(phase * 2.17f));
            }
            AudioClip clip = AudioClip.Create(soundName, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

    }
}
