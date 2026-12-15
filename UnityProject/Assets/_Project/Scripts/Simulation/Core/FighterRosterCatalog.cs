namespace Fighter.Simulation.Core
{
    /// <summary>
    /// Deterministic 60Hz roster catalog for all 13 unique satirical World Leaders.
    /// Every fighter owns distinct frame-data tuning, a bespoke Unique Signature Move (SpecialCommand: 22+Atk / Down+S),
    /// an alternate Lv.1 Hyper (HyperLv1B: 214+MH / Back+MH), custom cancel traits, and a named signature BnB Custom Combo.
    /// </summary>
    public static class FighterRosterCatalog
    {
        public const int IdTheDon = 0;          // Donald Trump — THE MOGUL
        public const int IdTheTsar = 1;         // Vladimir Putin — THE BEAR TACTICIAN
        public const int IdIronHawk = 2;        // Benjamin Netanyahu — THE IRON HAWK
        public const int IdLaDoctora = 3;       // Claudia Sheinbaum — LA DOCTORA
        public const int IdElComandante = 4;    // Nicolas Maduro — EL COMANDANTE
        public const int IdTheChainsaw = 5;     // Javier Milei — THE CHAINSAW
        public const int IdQueenElizabeth = 6;  // Reina Isabel II — THE ETERNAL QUEEN
        public const int IdKingCharles = 7;     // Principe-Rey Carlos III — KING CHARLES
        public const int IdTheDefender = 8;     // Volodymyr Zelenskyy — THE DEFENDER
        public const int IdTheChancellor = 9;   // Friedrich Merz — THE CHANCELLOR
        public const int IdLeStratege = 10;     // Emmanuel Macron — LE STRATEGE
        public const int IdSupremeMarshal = 11; // Kim Jong Un — THE SUPREME MARSHAL
        public const int IdJadeDragon = 12;     // Xi Jinping — THE JADE DRAGON

        private struct UniqueKit
        {
            public FighterComboTrait Traits;
            public int ReachBonusMilli;
            public string CmdName;
            public string CmdDesc;
            public HitHeightKind CmdHeight;
            public int CmdStartup;
            public int CmdActive;
            public int CmdRecovery;
            public int CmdDamage;
            public int CmdVelX;
            public int CmdKbX;
            public int CmdKbY;
            public bool CmdLaunches;
            public bool CmdWallBounce;
            public bool CmdGroundBounce;
            public bool CmdArmor;
            public bool CmdInvuln;
            public bool CmdProjectile;
            public bool CmdTwinProjectile;
            public int CmdProjSpeed;
            public bool CmdTeleport;
            public bool CmdArmorBreak;
            public int CmdStealMeter;
            public int CmdHealSelf;
            public string Hyper1BName;
            public bool Hyper1BTwinProj;
            public bool Hyper1BInvulnRush;
            public int Hyper1BVelX;
            public string ComboName;
            public string ComboRoute;
        }

        private static readonly SimFighterSpec[] Roster =
        {
            // 0: THE MOGUL — Heavy Zoner / Armored Bruiser (Meter-stealing Overhead Slam + Twin Tariff Beam)
            BuildFighter(0, "TheMogul", "THE MOGUL", 1080000, 96, 80, 230, 415, false,
                "Executive Jab", "Gold Forearm", "Billionaire Charge", "Golden Uppercut",
                "Executive Order", "Yuge Wall", "You're Fired!", "Prime Time Barrage", "GOLDEN TOWER SLAM", "Deportation Snap",
                new UniqueKit
                {
                    Traits = FighterComboTrait.ArmoredHeavy,
                    ReachBonusMilli = 120,
                    CmdName = "Hostile Takeover",
                    CmdDesc = "Armored overhead slam • Steals 350 Super Meter • Ground Bounce",
                    CmdHeight = HitHeightKind.Overhead, CmdStartup = 11, CmdActive = 6, CmdRecovery = 15,
                    CmdDamage = 112000, CmdVelX = 190, CmdKbX = 180, CmdKbY = 260,
                    CmdGroundBounce = true, CmdArmor = true, CmdArmorBreak = true, CmdStealMeter = 350,
                    Hyper1BName = "TWIN TARIFF CANNON", Hyper1BTwinProj = true, Hyper1BVelX = 80,
                    ComboName = "GOLD TOWER BAILOUT",
                    ComboRoute = "L -> M -> H -> Down+S (Takeover) -> S -> j.L -> j.M -> j.S -> 214+MH"
                }),

            // 1: THE BEAR TACTICIAN — Grappler / Counter-Striker (Unblockable Judo Throw + Arctic Suplex)
            BuildFighter(1, "TheBearTactician", "THE BEAR TACTICIAN", 1020000, 126, 104, 290, 440, true,
                "Sambo Palm", "Siberian Kick", "Tactical Heel", "Winter Uppercut",
                "Kodiak Wave", "Frost Counter DP", "Ippon Judo Rush", "Red Square Rush", "ICE-BREAKER POUND", "Exile Throw",
                new UniqueKit
                {
                    Traits = FighterComboTrait.GrapplerCancel,
                    ReachBonusMilli = 60,
                    CmdName = "Siberian Seoi-Nage",
                    CmdDesc = "Unblockable Judo Command Throw • Launches for Air Follow-up",
                    CmdHeight = HitHeightKind.Unblockable, CmdStartup = 7, CmdActive = 5, CmdRecovery = 16,
                    CmdDamage = 124000, CmdVelX = 240, CmdKbX = 135, CmdKbY = 470,
                    CmdLaunches = true, CmdArmor = true,
                    Hyper1BName = "ARCTIC TUNDRA SUPLEX", Hyper1BInvulnRush = true, Hyper1BVelX = 360,
                    ComboName = "KREMLIN IPPON LOOP",
                    ComboRoute = "L -> M -> 214+Atk (Rush) -> Down+S (Seoi-Nage) -> j.L -> j.M -> j.H -> 214+MH"
                }),

            // 2: THE IRON HAWK — Tactical Zoner / Special-to-Special Intercept
            BuildFighter(2, "IronHawk", "THE IRON HAWK", 990000, 114, 98, 275, 435, false,
                "Tactical Jab", "Iron Backhand", "Summit Counter", "Dome Rising Upper",
                "Holo Intercept", "Sky Shield DP", "Hawk Blitz", "Tactical Barrage", "IRON DOME OVERDRIVE", "Diplomatic Eject",
                new UniqueKit
                {
                    Traits = FighterComboTrait.SpecialToSpecialCancel,
                    ReachBonusMilli = 150,
                    CmdName = "Iron Dome Intercept",
                    CmdDesc = "Invuln counter-pulse • Cancels straight into Holo Intercept",
                    CmdHeight = HitHeightKind.Mid, CmdStartup = 6, CmdActive = 6, CmdRecovery = 14,
                    CmdDamage = 94000, CmdVelX = 110, CmdKbX = 240, CmdKbY = 180,
                    CmdInvuln = true, CmdProjectile = true, CmdProjSpeed = 420, CmdArmorBreak = true,
                    Hyper1BName = "SKY RADAR SALVO", Hyper1BTwinProj = true, Hyper1BVelX = 90,
                    ComboName = "INTERCEPT LOCKDOWN",
                    ComboRoute = "L -> M -> H -> Down+S (Intercept) -> 236+Atk (Rapid Cancel) -> 214+MH"
                }),

            // 3: LA DOCTORA — Technical Double-Jab Energy Striker
            BuildFighter(3, "LaDoctora", "LA DOCTORA", 950000, 132, 114, 315, 455, true,
                "Kinetic Palm", "Solar Spin Kick", "Emerald Arc", "Transform Uppercut",
                "Photon Wave", "Lab Spark DP", "Metro Dash", "Scientific Resonance", "SUPERNOVA EQUATION", "Agenda Shift",
                new UniqueKit
                {
                    Traits = FighterComboTrait.DoubleJabChain,
                    ReachBonusMilli = 90,
                    CmdName = "Quantum Pulse Surge",
                    CmdDesc = "Fast launching wave • Restores 18k HP on hit • Air-combo starter",
                    CmdHeight = HitHeightKind.Mid, CmdStartup = 7, CmdActive = 6, CmdRecovery = 13,
                    CmdDamage = 92000, CmdVelX = 140, CmdKbX = 115, CmdKbY = 485,
                    CmdLaunches = true, CmdHealSelf = 18000,
                    Hyper1BName = "SOLAR COLLIDER BEAM", Hyper1BTwinProj = true, Hyper1BVelX = 120,
                    ComboName = "EQUATION CASCADE",
                    ComboRoute = "L -> L -> M -> H -> Down+S (Quantum) -> j.L -> j.M -> j.S -> 214+MH"
                }),

            // 4: EL COMANDANTE — Heavy Armored Grappler Powerhouse
            BuildFighter(4, "ElComandante", "EL COMANDANTE", 1120000, 92, 78, 220, 410, false,
                "Heavy Hook", "Double Lariat", "Seismic Slam", "Power Uppercut",
                "Crimson Shock", "Iron Guard AA", "Bolivar Rush", "Tremor Barrage", "EARTHQUAKE SLAM", "Heavy Toss",
                new UniqueKit
                {
                    Traits = FighterComboTrait.ArmoredHeavy | FighterComboTrait.GrapplerCancel,
                    ReachBonusMilli = 130,
                    CmdName = "Caracas Bearhug",
                    CmdDesc = "Unblockable armored slam • Wall Bounce • Shatters Guard",
                    CmdHeight = HitHeightKind.Unblockable, CmdStartup = 9, CmdActive = 6, CmdRecovery = 17,
                    CmdDamage = 134000, CmdVelX = 210, CmdKbX = 420, CmdKbY = 190,
                    CmdWallBounce = true, CmdArmor = true, CmdArmorBreak = true,
                    Hyper1BName = "MEGATON LARIAT", Hyper1BInvulnRush = true, Hyper1BVelX = 340,
                    ComboName = "SEISMIC ANCHOR CRUSH",
                    ComboRoute = "c.L -> M -> H (Armor) -> Down+S (Bearhug) -> Wall Bounce -> 214+MH"
                }),

            // 5: THE CHAINSAW — Hyper Speed Reverse-Beat Teleport Rushdown
            BuildFighter(5, "TheChainsaw", "THE CHAINSAW", 910000, 154, 128, 375, 470, true,
                "Wild Slash", "Volt Flying Kick", "Anarcho Lunge", "Spark Uppercut",
                "Afuera Wave", "Liberty Spark DP", "Chainsaw Rush", "Shock Therapy Hyper", "AFUERA!! MAXIMUM CUT", "Budget Slash",
                new UniqueKit
                {
                    Traits = FighterComboTrait.ReverseBeat,
                    ReachBonusMilli = 80,
                    CmdName = "Afuera! Flash Blink",
                    CmdDesc = "Crossup Teleport behind rival • Overhead slash • Ground Bounce",
                    CmdHeight = HitHeightKind.Overhead, CmdStartup = 8, CmdActive = 5, CmdRecovery = 13,
                    CmdDamage = 98000, CmdVelX = 160, CmdKbX = 160, CmdKbY = 230,
                    CmdTeleport = true, CmdGroundBounce = true,
                    Hyper1BName = "ZERO DEFICIT FRENZY", Hyper1BInvulnRush = true, Hyper1BVelX = 420,
                    ComboName = "ANARCHO REVERSE BLITZ",
                    ComboRoute = "H -> M -> L (Reverse Beat) -> Down+S (Blink) -> S -> j.L -> j.M -> j.H -> 214+MH"
                }),

            // 6: THE ETERNAL QUEEN — Reverse-Beat Royal Handbag Trickster
            BuildFighter(6, "QueenElizabeth", "THE ETERNAL QUEEN", 960000, 136, 120, 325, 455, true,
                "Handbag Jab", "Royal Purse Swing", "Crown Spinning Smash", "Majesty Uppercut",
                "Crown Decree Beam", "Buckingham Guard DP", "Corgi Blitz Rush", "Platinum Jubilee Barrage", "GOD SAVE THE COMBO!!", "Royal Dismissal",
                new UniqueKit
                {
                    Traits = FighterComboTrait.ReverseBeat,
                    ReachBonusMilli = 130,
                    CmdName = "Royal Handbag Smite",
                    CmdDesc = "Armor-Break Overhead purse smack • Steals 300 Meter • Ground Bounce",
                    CmdHeight = HitHeightKind.Overhead, CmdStartup = 8, CmdActive = 5, CmdRecovery = 13,
                    CmdDamage = 104000, CmdVelX = 210, CmdKbX = 170, CmdKbY = 250,
                    CmdGroundBounce = true, CmdArmorBreak = true, CmdStealMeter = 300,
                    Hyper1BName = "CORGI CAVALRY STAMPEDE", Hyper1BInvulnRush = true, Hyper1BVelX = 390,
                    ComboName = "PLATINUM JUBILEE LOOP",
                    ComboRoute = "H -> M -> L (Reverse Beat) -> Down+S (Handbag) -> S -> j.L -> j.M -> j.S -> 214+MH"
                }),

            // 7: KING CHARLES — Long-Reach Royal Scepter Footsies Master
            BuildFighter(7, "KingCharles", "KING CHARLES", 1010000, 114, 100, 270, 432, false,
                "Scepter Poke", "Crescent Scepter Slash", "Regal Cleave", "Coronation Uppercut",
                "Royal Crest Wave", "Crown Guard DP", "Cavalry Lunge", "Sovereign Barrage", "IMPERIAL CORONATION", "Royal Banishment",
                new UniqueKit
                {
                    Traits = FighterComboTrait.LongReachPoker,
                    ReachBonusMilli = 320,
                    CmdName = "Sovereign Scepter Thrust",
                    CmdDesc = "Extreme-range scepter pierce • Armor Break • Wall Bounce",
                    CmdHeight = HitHeightKind.Mid, CmdStartup = 9, CmdActive = 6, CmdRecovery = 14,
                    CmdDamage = 108000, CmdVelX = 240, CmdKbX = 410, CmdKbY = 165,
                    CmdWallBounce = true, CmdArmorBreak = true,
                    Hyper1BName = "ROYAL DECREE CRESCENT", Hyper1BTwinProj = true, Hyper1BVelX = 150,
                    ComboName = "BUCKINGHAM FOOTSIES",
                    ComboRoute = "L -> M -> c.H (Sweep) -> Down+S (Scepter) -> Wall Bounce -> 214+MH"
                }),

            // 8: THE DEFENDER — Double-Jab Resilient Counter Brawler
            BuildFighter(8, "TheDefender", "THE DEFENDER", 1040000, 118, 102, 285, 440, false,
                "Frontline Jab", "Counter Hook", "Steel Shoulder", "Shield Uppercut",
                "Trident Wave", "Bastion Counter DP", "Resolve Charge", "Unbreakable Barrage", "AEGIS COUNTERSTORM", "Line Push",
                new UniqueKit
                {
                    Traits = FighterComboTrait.DoubleJabChain,
                    ReachBonusMilli = 100,
                    CmdName = "Iron Will Counter",
                    CmdDesc = "Invuln counter-blow • Restores 26k HP • Launches high",
                    CmdHeight = HitHeightKind.Mid, CmdStartup = 6, CmdActive = 6, CmdRecovery = 15,
                    CmdDamage = 106000, CmdVelX = 175, CmdKbX = 140, CmdKbY = 475,
                    CmdLaunches = true, CmdInvuln = true, CmdHealSelf = 26000,
                    Hyper1BName = "TRIDENT VANGUARD", Hyper1BInvulnRush = true, Hyper1BVelX = 360,
                    ComboName = "FRONTLINE RESOLVE",
                    ComboRoute = "L -> L -> M -> H -> Down+S (Counter) -> j.L -> j.M -> j.S -> 214+MH"
                }),

            // 9: THE CHANCELLOR — Long-Reach Precision + Special-to-Special Cancel
            BuildFighter(9, "TheChancellor", "THE CHANCELLOR", 980000, 116, 104, 275, 430, false,
                "Precision Jab", "Extended Side Kick", "Eagle Reach", "Golden Rising Cut",
                "Amber Vector", "Order Counter DP", "Autobahn Lunge", "Precision Protocol", "FEDERAL OVERDRIVE", "Motion Dismiss",
                new UniqueKit
                {
                    Traits = FighterComboTrait.LongReachPoker | FighterComboTrait.SpecialToSpecialCancel,
                    ReachBonusMilli = 300,
                    CmdName = "Autobahn Precision Kick",
                    CmdDesc = "Long-range Armor-Break strike • Cancels into Amber Vector",
                    CmdHeight = HitHeightKind.Mid, CmdStartup = 8, CmdActive = 5, CmdRecovery = 13,
                    CmdDamage = 102000, CmdVelX = 250, CmdKbX = 250, CmdKbY = 120,
                    CmdArmorBreak = true,
                    Hyper1BName = "BUNDESBANK LASER ARRAY", Hyper1BTwinProj = true, Hyper1BVelX = 100,
                    ComboName = "FEDERAL PRECISION LINK",
                    ComboRoute = "L -> M -> H -> Down+S (Autobahn) -> 236+Atk (Cancel) -> 214+MH"
                }),

            // 10: LE STRATEGE — Reverse-Beat Agile Savate Crossup Master
            BuildFighter(10, "LeStratege", "LE STRATEGE", 930000, 144, 124, 345, 465, true,
                "Savate Whip", "Spinning Savate", "Tricolore Sweep", "Flash Acro Kick",
                "Foil Thrust", "Parry Salute DP", "Champs Blitz", "Tricolore Barrage", "GRANDE FINALE SAVATE", "En Marche Snap",
                new UniqueKit
                {
                    Traits = FighterComboTrait.ReverseBeat,
                    ReachBonusMilli = 140,
                    CmdName = "Elysee Phantom Step",
                    CmdDesc = "Crossup Teleport behind rival • Savate Low-Sweep launcher",
                    CmdHeight = HitHeightKind.Low, CmdStartup = 7, CmdActive = 5, CmdRecovery = 12,
                    CmdDamage = 94000, CmdVelX = 140, CmdKbX = 130, CmdKbY = 445,
                    CmdTeleport = true, CmdLaunches = true,
                    Hyper1BName = "TOUR EIFFEL SAVATE STORM", Hyper1BInvulnRush = true, Hyper1BVelX = 410,
                    ComboName = "SAVATE CROSSUP WALTZ",
                    ComboRoute = "H -> M -> L (Reverse Beat) -> Down+S (Phantom) -> j.L -> j.M -> j.H -> 214+MH"
                }),

            // 11: THE SUPREME MARSHAL — Heavy Artillery Twin-Projectile Zoner
            BuildFighter(11, "SupremeMarshal", "THE SUPREME MARSHAL", 1100000, 94, 80, 228, 415, false,
                "Marshal Slap", "Rocket Forearm", "Bunker Charge", "Launch Pad Upper",
                "Ballistic Wave", "Silo Shield DP", "Red Button Rush", "Parade Barrage", "ORBITAL MISSILE SALVO", "Launch Eject",
                new UniqueKit
                {
                    Traits = FighterComboTrait.ArmoredHeavy,
                    ReachBonusMilli = 180,
                    CmdName = "Red Button Payload",
                    CmdDesc = "Fires Twin Ballistic Waves • Armor Break • Full-Screen pressure",
                    CmdHeight = HitHeightKind.Mid, CmdStartup = 11, CmdActive = 6, CmdRecovery = 17,
                    CmdDamage = 96000, CmdVelX = 40, CmdKbX = 280, CmdKbY = 140,
                    CmdArmor = true, CmdProjectile = true, CmdTwinProjectile = true, CmdProjSpeed = 365, CmdArmorBreak = true,
                    Hyper1BName = "ICBM BARRAGE PROTOCOL", Hyper1BTwinProj = true, Hyper1BVelX = 60,
                    ComboName = "PARADE ARTILLERY ZONE",
                    ComboRoute = "L -> M -> H -> Down+S (Twin Payload) -> 214+MH (ICBM Salvo)"
                }),

            // 12: THE JADE DRAGON — Disciplined Control + Special-to-Special Wall Palm
            BuildFighter(12, "JadeDragon", "THE JADE DRAGON", 1030000, 118, 104, 285, 438, false,
                "Jade Palm", "Silk Road Kick", "Dynasty Sweep", "Rising Dragon Upper",
                "Dragon Pulse", "Great Wall DP", "Imperial Rush", "Dragon Wave Hyper", "GOLDEN DRAGON ASCENSION", "Wall Banish",
                new UniqueKit
                {
                    Traits = FighterComboTrait.SpecialToSpecialCancel,
                    ReachBonusMilli = 180,
                    CmdName = "Great Wall Palm",
                    CmdDesc = "Armored Wall-Bounce palm • Heals 20k HP • Cancels into Dragon Pulse",
                    CmdHeight = HitHeightKind.Mid, CmdStartup = 9, CmdActive = 6, CmdRecovery = 14,
                    CmdDamage = 108000, CmdVelX = 210, CmdKbX = 400, CmdKbY = 175,
                    CmdWallBounce = true, CmdArmor = true, CmdHealSelf = 20000,
                    Hyper1BName = "BELT & ROAD TWIN DRAGON", Hyper1BTwinProj = true, Hyper1BVelX = 140,
                    ComboName = "FIVE-YEAR PLAN COMBO",
                    ComboRoute = "L -> M -> H -> Down+S (Wall Palm) -> 236+Atk (Cancel) -> 214+MH"
                })
        };

        public static int Count => Roster.Length;

        public static ref readonly SimFighterSpec Get(int characterId)
        {
            int idx = (characterId >= 0 && characterId < Roster.Length) ? characterId : 0;
            return ref Roster[idx];
        }

        private static SimFighterSpec BuildFighter(
            int id, string code, string display, int maxHp,
            int walkF, int walkB, int dash, int jumpY, bool airDash,
            string nL, string nM, string nH, string nS,
            string spProj, string spAa, string spRush,
            string hyp1, string hyp3, string snap,
            UniqueKit kit)
        {
            bool heavyType = maxHp >= 1010000;
            int dmgMod = heavyType ? 105 : 95;
            int spdOffset = heavyType ? 1 : 0;
            int reach = kit.ReachBonusMilli;

            return new SimFighterSpec
            {
                CharacterId = id,
                CodeName = code,
                DisplayName = display,
                MaxHealth = maxHp,
                WalkForwardSpeed = Fx32.FromMilli(walkF),
                WalkBackSpeed = Fx32.FromMilli(walkB),
                DashSpeed = Fx32.FromMilli(dash),
                JumpVelocityY = Fx32.FromMilli(jumpY),
                HasAirDash = airDash,
                ComboTraits = kit.Traits,
                SignatureMoveName = kit.CmdName,
                SignatureMoveDesc = kit.CmdDesc,
                SecondaryHyperName = kit.Hyper1BName,
                CustomComboName = kit.ComboName,
                CustomComboRoute = kit.ComboRoute,
                AssistAlphaMove = MoveKind.SpecialProjectile,
                AssistBetaMove = MoveKind.SpecialAntiAir,
                AssistGammaMove = MoveKind.SpecialRush,
                Moves = new[]
                {
                    new SimMoveSpec { Kind = MoveKind.Light, Name = nL, Pose = SpritePoseKind.AttackLight, Height = HitHeightKind.Mid, StartupFrames = 3 + spdOffset, ActiveFrames = 3, RecoveryFrames = 6 + spdOffset, Damage = 330 * dmgMod, GuardDamage = 45, MeterGain = 55, HitstunFrames = 16, BlockstunFrames = 10, HitstopFrames = 4, Knockback = new FxVec2(Fx32.FromMilli(72), Fx32.Zero), LocalHitbox = new FxRect(Fx32.FromMilli(320), Fx32.FromMilli(1150), Fx32.FromMilli(1950 + reach / 2), Fx32.FromMilli(2100)) },
                    new SimMoveSpec { Kind = MoveKind.Medium, Name = nM, Pose = SpritePoseKind.AttackHeavy, Height = HitHeightKind.Mid, StartupFrames = 6 + spdOffset, ActiveFrames = 4, RecoveryFrames = 10 + spdOffset, Damage = 590 * dmgMod, GuardDamage = 80, MeterGain = 80, HitstunFrames = 20, BlockstunFrames = 13, HitstopFrames = 6, Knockback = new FxVec2(Fx32.FromMilli(92), Fx32.Zero), LocalHitbox = new FxRect(Fx32.FromMilli(400), Fx32.FromMilli(950), Fx32.FromMilli(2200 + reach), Fx32.FromMilli(2200)) },
                    new SimMoveSpec { Kind = MoveKind.Heavy, Name = nH, Pose = SpritePoseKind.AttackHeavy, Height = HitHeightKind.Overhead, StartupFrames = 10 + spdOffset, ActiveFrames = 5, RecoveryFrames = 13 + spdOffset, Damage = 900 * dmgMod, ChipDamage = 5500, GuardDamage = 135, MeterGain = 110, HitstunFrames = 24, BlockstunFrames = 16, HitstopFrames = 9, HasSuperArmor = heavyType || (kit.Traits & FighterComboTrait.ArmoredHeavy) != 0, VelocityOnStartup = new FxVec2(Fx32.FromMilli(165), Fx32.Zero), Knockback = new FxVec2(Fx32.FromMilli(145), Fx32.FromMilli(65)), LocalHitbox = new FxRect(Fx32.FromMilli(350), Fx32.FromMilli(900), Fx32.FromMilli(2400 + reach), Fx32.FromMilli(2350)) },
                    new SimMoveSpec { Kind = MoveKind.Launcher, Name = nS, Pose = SpritePoseKind.Launcher, Height = HitHeightKind.Mid, StartupFrames = 8 + spdOffset, ActiveFrames = 5, RecoveryFrames = 17, Damage = 780 * dmgMod, GuardDamage = 110, MeterGain = 100, HitstunFrames = 38, BlockstunFrames = 14, HitstopFrames = 10, Launches = true, VelocityOnStartup = new FxVec2(Fx32.FromMilli(90), Fx32.Zero), Knockback = new FxVec2(Fx32.FromMilli(75), Fx32.FromMilli(505)), LocalHitbox = new FxRect(Fx32.FromMilli(280), Fx32.FromMilli(750), Fx32.FromMilli(2320 + reach / 2), Fx32.FromMilli(2800)) },
                    new SimMoveSpec { Kind = MoveKind.CrouchLight, Name = "Low " + nL, Pose = SpritePoseKind.AttackLight, Height = HitHeightKind.Low, StartupFrames = 4 + spdOffset, ActiveFrames = 3, RecoveryFrames = 7, Damage = 300 * dmgMod, GuardDamage = 40, MeterGain = 50, HitstunFrames = 14, BlockstunFrames = 9, HitstopFrames = 4, Knockback = new FxVec2(Fx32.FromMilli(80), Fx32.Zero), LocalHitbox = new FxRect(Fx32.FromMilli(320), Fx32.FromMilli(100), Fx32.FromMilli(1850 + reach / 2), Fx32.FromMilli(950)) },
                    new SimMoveSpec { Kind = MoveKind.CrouchMedium, Name = "Low " + nM, Pose = SpritePoseKind.AttackHeavy, Height = HitHeightKind.Low, StartupFrames = 7 + spdOffset, ActiveFrames = 4, RecoveryFrames = 11, Damage = 550 * dmgMod, GuardDamage = 75, MeterGain = 75, HitstunFrames = 18, BlockstunFrames = 12, HitstopFrames = 6, Knockback = new FxVec2(Fx32.FromMilli(135), Fx32.Zero), LocalHitbox = new FxRect(Fx32.FromMilli(380), Fx32.FromMilli(100), Fx32.FromMilli(2250 + reach), Fx32.FromMilli(920)) },
                    new SimMoveSpec { Kind = MoveKind.CrouchHeavy, Name = "Sweep " + nH, Pose = SpritePoseKind.Launcher, Height = HitHeightKind.Low, StartupFrames = 9 + spdOffset, ActiveFrames = 5, RecoveryFrames = 15, Damage = 820 * dmgMod, GuardDamage = 120, MeterGain = 95, HitstunFrames = 32, BlockstunFrames = 15, HitstopFrames = 9, Launches = true, VelocityOnStartup = new FxVec2(Fx32.FromMilli(180), Fx32.Zero), Knockback = new FxVec2(Fx32.FromMilli(110), Fx32.FromMilli(460)), LocalHitbox = new FxRect(Fx32.FromMilli(300), Fx32.Zero, Fx32.FromMilli(2380 + reach), Fx32.FromMilli(1150)) },
                    new SimMoveSpec { Kind = MoveKind.AirLight, Name = "Air " + nL, Pose = SpritePoseKind.AttackLight, Height = HitHeightKind.Overhead, StartupFrames = 4, ActiveFrames = 4, RecoveryFrames = 7, Damage = 320 * dmgMod, GuardDamage = 40, MeterGain = 50, HitstunFrames = 17, BlockstunFrames = 10, HitstopFrames = 4, Knockback = new FxVec2(Fx32.FromMilli(75), Fx32.FromMilli(210)), LocalHitbox = new FxRect(Fx32.FromMilli(250), Fx32.FromMilli(450), Fx32.FromMilli(1780 + reach / 2), Fx32.FromMilli(1850)) },
                    new SimMoveSpec { Kind = MoveKind.AirMedium, Name = "Air " + nM, Pose = SpritePoseKind.AttackHeavy, Height = HitHeightKind.Overhead, StartupFrames = 6, ActiveFrames = 4, RecoveryFrames = 9, Damage = 540 * dmgMod, GuardDamage = 75, MeterGain = 70, HitstunFrames = 21, BlockstunFrames = 12, HitstopFrames = 6, Knockback = new FxVec2(Fx32.FromMilli(85), Fx32.FromMilli(220)), LocalHitbox = new FxRect(Fx32.FromMilli(250), Fx32.FromMilli(380), Fx32.FromMilli(1980 + reach / 2), Fx32.FromMilli(1880)) },
                    new SimMoveSpec { Kind = MoveKind.AirHeavy, Name = "Air " + nH, Pose = SpritePoseKind.AttackHeavy, Height = HitHeightKind.Overhead, StartupFrames = 8, ActiveFrames = 5, RecoveryFrames = 12, Damage = 780 * dmgMod, GuardDamage = 115, MeterGain = 95, HitstunFrames = 25, BlockstunFrames = 14, HitstopFrames = 8, Knockback = new FxVec2(Fx32.FromMilli(135), Fx32.FromMilli(140)), LocalHitbox = new FxRect(Fx32.FromMilli(250), Fx32.FromMilli(200), Fx32.FromMilli(2150 + reach / 2), Fx32.FromMilli(1850)) },
                    new SimMoveSpec { Kind = MoveKind.AirSpike, Name = "Air Knockdown", Pose = SpritePoseKind.Launcher, Height = HitHeightKind.Overhead, StartupFrames = 9, ActiveFrames = 5, RecoveryFrames = 13, Damage = 830 * dmgMod, GuardDamage = 115, MeterGain = 100, HitstunFrames = 34, BlockstunFrames = 14, HitstopFrames = 10, CausesGroundBounce = true, Knockback = new FxVec2(Fx32.FromMilli(175), Fx32.FromMilli(-380)), LocalHitbox = new FxRect(Fx32.FromMilli(200), Fx32.FromMilli(100), Fx32.FromMilli(2100), Fx32.FromMilli(1780)) },
                    new SimMoveSpec { Kind = MoveKind.SpecialProjectile, Name = spProj, Pose = SpritePoseKind.Special, Height = HitHeightKind.Mid, StartupFrames = 10 + spdOffset, ActiveFrames = 4, RecoveryFrames = 16, Damage = 720 * dmgMod, ChipDamage = 12000, GuardDamage = 100, MeterGain = 90, HitstunFrames = 22, BlockstunFrames = 15, HitstopFrames = 6, SpawnsProjectile = true, ProjectileSpeed = Fx32.FromMilli(heavyType ? 295 : 345), Knockback = new FxVec2(Fx32.FromMilli(220), Fx32.FromMilli(70)), LocalHitbox = new FxRect(Fx32.FromMilli(450), Fx32.FromMilli(950), Fx32.FromMilli(1850), Fx32.FromMilli(2050)) },
                    new SimMoveSpec { Kind = MoveKind.SpecialAntiAir, Name = spAa, Pose = SpritePoseKind.Launcher, Height = HitHeightKind.Mid, StartupFrames = 5 + spdOffset, ActiveFrames = 8, RecoveryFrames = 19, Damage = 920 * dmgMod, ChipDamage = 13000, GuardDamage = 145, MeterGain = 110, HitstunFrames = 30, BlockstunFrames = 15, HitstopFrames = 9, InvulnerableStartup = true, Launches = true, VelocityOnStartup = new FxVec2(Fx32.FromMilli(100), Fx32.FromMilli(180)), Knockback = new FxVec2(Fx32.FromMilli(135), Fx32.FromMilli(430)), LocalHitbox = new FxRect(Fx32.FromMilli(250), Fx32.FromMilli(200), Fx32.FromMilli(2050), Fx32.FromMilli(3100)) },
                    new SimMoveSpec { Kind = MoveKind.SpecialRush, Name = spRush, Pose = SpritePoseKind.Special, Height = HitHeightKind.Mid, StartupFrames = 9 + spdOffset, ActiveFrames = 8, RecoveryFrames = 15, Damage = 980 * dmgMod, ChipDamage = 14000, GuardDamage = 155, MeterGain = 115, HitstunFrames = 32, BlockstunFrames = 16, HitstopFrames = 10, HasSuperArmor = heavyType, CausesWallBounce = heavyType, CausesGroundBounce = !heavyType, VelocityOnStartup = new FxVec2(Fx32.FromMilli(310), Fx32.Zero), Knockback = new FxVec2(Fx32.FromMilli(390), Fx32.FromMilli(170)), LocalHitbox = new FxRect(Fx32.FromMilli(320), Fx32.FromMilli(750), Fx32.FromMilli(2450), Fx32.FromMilli(2250)) },
                    // Unique per-character Signature Command Move (22+Atk OR Down+S)!
                    new SimMoveSpec
                    {
                        Kind = MoveKind.SpecialCommand, Name = kit.CmdName, Pose = kit.CmdLaunches ? SpritePoseKind.Launcher : SpritePoseKind.Special,
                        Height = kit.CmdHeight, StartupFrames = kit.CmdStartup, ActiveFrames = kit.CmdActive, RecoveryFrames = kit.CmdRecovery,
                        Damage = kit.CmdDamage, ChipDamage = 15000, GuardDamage = kit.CmdArmorBreak ? 240 : 150, MeterGain = 135,
                        HitstunFrames = 34, BlockstunFrames = 16, HitstopFrames = 11,
                        Launches = kit.CmdLaunches, CausesWallBounce = kit.CmdWallBounce, CausesGroundBounce = kit.CmdGroundBounce,
                        HasSuperArmor = kit.CmdArmor, InvulnerableStartup = kit.CmdInvuln,
                        SpawnsProjectile = kit.CmdProjectile, TwinProjectile = kit.CmdTwinProjectile,
                        ProjectileSpeed = Fx32.FromMilli(kit.CmdProjSpeed > 0 ? kit.CmdProjSpeed : 340),
                        CrossupTeleport = kit.CmdTeleport, ArmorBreak = kit.CmdArmorBreak,
                        StealMeter = kit.CmdStealMeter, HealSelf = kit.CmdHealSelf,
                        VelocityOnStartup = new FxVec2(Fx32.FromMilli(kit.CmdVelX), Fx32.Zero),
                        Knockback = new FxVec2(Fx32.FromMilli(kit.CmdKbX), Fx32.FromMilli(kit.CmdKbY)),
                        LocalHitbox = new FxRect(Fx32.FromMilli(220), Fx32.FromMilli(400), Fx32.FromMilli(2520 + reach), Fx32.FromMilli(2550))
                    },
                    new SimMoveSpec { Kind = MoveKind.HyperLv1A, Name = hyp1, Pose = SpritePoseKind.Special, Height = HitHeightKind.Mid, StartupFrames = 6, ActiveFrames = 14, RecoveryFrames = 20, Damage = 2050 * dmgMod, ChipDamage = 36000, GuardDamage = 250, MeterCost = 1000, HitstunFrames = 38, BlockstunFrames = 20, HitstopFrames = 12, SuperFreezeFrames = 26, SpawnsProjectile = true, ProjectileSpeed = Fx32.FromMilli(440), VelocityOnStartup = new FxVec2(Fx32.FromMilli(220), Fx32.Zero), Launches = true, Knockback = new FxVec2(Fx32.FromMilli(340), Fx32.FromMilli(310)), LocalHitbox = new FxRect(Fx32.FromMilli(350), Fx32.FromMilli(500), Fx32.FromMilli(3200), Fx32.FromMilli(2450)) },
                    // Unique per-character Alternate Lv.1B Hyper (214+2Atk OR Back+M+H)!
                    new SimMoveSpec
                    {
                        Kind = MoveKind.HyperLv1B, Name = kit.Hyper1BName, Pose = SpritePoseKind.Special, Height = HitHeightKind.Mid,
                        StartupFrames = 6, ActiveFrames = 14, RecoveryFrames = 20, Damage = 2180 * dmgMod, ChipDamage = 38000, GuardDamage = 280,
                        MeterCost = 1000, HitstunFrames = 40, BlockstunFrames = 20, HitstopFrames = 13, SuperFreezeFrames = 26,
                        SpawnsProjectile = kit.Hyper1BTwinProj, TwinProjectile = kit.Hyper1BTwinProj, ProjectileSpeed = Fx32.FromMilli(470),
                        InvulnerableStartup = kit.Hyper1BInvulnRush, HasSuperArmor = kit.Hyper1BInvulnRush, ArmorBreak = true,
                        VelocityOnStartup = new FxVec2(Fx32.FromMilli(kit.Hyper1BVelX), Fx32.Zero),
                        Launches = true, CausesWallBounce = kit.Hyper1BInvulnRush,
                        Knockback = new FxVec2(Fx32.FromMilli(380), Fx32.FromMilli(320)),
                        LocalHitbox = new FxRect(Fx32.FromMilli(300), Fx32.FromMilli(450), Fx32.FromMilli(3300 + reach / 2), Fx32.FromMilli(2550))
                    },
                    new SimMoveSpec { Kind = MoveKind.HyperLv3, Name = hyp3, Pose = SpritePoseKind.Victory, Height = HitHeightKind.Unblockable, StartupFrames = 8, ActiveFrames = 12, RecoveryFrames = 24, Damage = 4000 * dmgMod, GuardDamage = 500, MeterCost = 3000, HitstunFrames = 52, BlockstunFrames = 24, HitstopFrames = 18, SuperFreezeFrames = 44, InvulnerableStartup = true, CausesWallBounce = true, Launches = true, Knockback = new FxVec2(Fx32.FromMilli(460), Fx32.FromMilli(440)), LocalHitbox = new FxRect(Fx32.FromMilli(100), Fx32.Zero, Fx32.FromMilli(3700), Fx32.FromMilli(3100)) },
                    new SimMoveSpec { Kind = MoveKind.Snapback, Name = snap, Pose = SpritePoseKind.AttackHeavy, Height = HitHeightKind.Mid, StartupFrames = 8, ActiveFrames = 6, RecoveryFrames = 15, Damage = 25000, MeterCost = 1000, HitstunFrames = 30, BlockstunFrames = 14, HitstopFrames = 12, IsSnapback = true, Knockback = new FxVec2(Fx32.FromMilli(500), Fx32.FromMilli(220)), LocalHitbox = new FxRect(Fx32.FromMilli(320), Fx32.FromMilli(700), Fx32.FromMilli(2250), Fx32.FromMilli(2200)) }
                }
            };
        }
    }
}
