namespace MadBajaj.EditorTools
{
    /// <summary>
    /// The 20 level layouts. Edit here, then run Tools > Mad Bajaj > Rebuild All Levels
    /// (or tweak a finished scene by hand with the ProBuilder window).
    /// </summary>
    public static class Levels
    {
        public static void Lay(int n, Track t)
        {
            t.Rail().S(28).Rail(n <= 2);
            switch (n)
            {
                // ---------------- Sunset City ----------------
                case 1:
                    t.Hint("Tahan GAS untuk jalan, panah kiri/kanan untuk belok", "Hold GAS to drive, left/right arrows to steer", 28);
                    t.S(40).Coins(8).Turn(35, 60).Coins(6).S(30).CoinWave(8).Turn(-35, 60).Coins(6);
                    t.S(36).Coins(6).Hint("Ngebut! Lompati celahnya!", "Full speed! Jump the gap!");
                    t.Jump(14, 14, 9).Coins(5).S(56).CoinWave(8).Check();
                    t.Bumps(3, 48, 1.4f).Coins(6).S(30);
                    t.Jump(15, 16, 11).Coins(5).S(50).Crates(.6f, 5, 2).Turn(30, 60).Coins(5).S(20); break;
                case 2:
                    t.S(30).Coins(6).Turn(-60, 50).Coins(8).Turn(60, 50).Coins(8).S(30).Hint("Injak panah biru buat ngebut!", "Hit the blue arrows for a speed boost!", 20);
                    t.S(24).Boost(34).Jump(16, 18, 18).Coins(6).S(64).CoinWave(10).Check();
                    t.Slope(50, 9).Coins(7).Turn(80, 45).Coins(9).Slope(44, -7).Coins(6);
                    t.S(34).Crates(.7f, 4, 3).Jump(15, 17, 12).Coins(5).S(56).Coins(6).Turn(-40, 55); break;
                case 3:
                    t.Hint("Di udara, tahan STUNT untuk BACKFLIP!", "In the air, hold STUNT to do a BACKFLIP!", 0);
                    t.S(40).Coins(6).S(20).Boost(36).Jump(18, 26, 22, 0).Coins(7).S(70).CoinWave(10).Check();
                    t.Turn(90, 42, 14).Coins(9).Bumps(4, 60, 1.8f).Coins(8).Turn(-90, 42, 14).Coins(9).S(30).Boost(38);
                    t.Jump(18, 28, 26, 0).Ring().Coins(6).S(74).Cones(.4f, .9f, 8, -3, 3).Turn(-30, 60).Coins(5); break;
                case 4:
                    t.S(36).Coins(6).Hint("Awas palu! Atur waktunya", "Watch the hammers! Time your run");
                    t.S(44).Hammer(.6f, 3.4f).Coins(6, -3, 3).S(36).Hammer(.6f, 3.4f, .5f).Coins(5, 3, -3).Check();
                    t.Turn(-70, 45).Coins(8).S(34).Jump(16, 20, 15).Coins(6).S(56).Coins(6).Slope(50, 10).Coins(6).Check();
                    t.W(6).S(50).Coins(8).W(9).Turn(70, 45).Coins(8).S(40).Hammer(.5f, 2.9f).S(24).Boost(36).Jump(17, 22, 22).Ring().Coins(6).S(66).CoinWave(8); break;
                case 5:
                    t.S(36).Coins(6).Turn(40, 55).Coins(6).S(26).Hint("LOOPING! Gas terus, jangan ragu!", "LOOP! Keep the gas on, don't hesitate!").Rail().S(30).Boost(37, .6f).Loop().Coins(12).S(40).Rail(false).Coins(5).Check();
                    t.Turn(-80, 45, 14).Coins(9).S(36).Jump(16, 20, 15).Coins(6).S(54).Hammer(.75f, 3.2f).Coins(6).Turn(70, 45).Coins(7).Check();
                    t.S(24).Boost(39).Jump(18, 28, 28, 0).Ring().Coins(6).S(76).CoinWave(10).Bumps(3, 45, 1.6f).S(26); break;

                // ---------------- Tropic Beach ----------------
                case 6:
                    t.S(36).Coins(6).Turn(-45, 50).Coins(6).S(30).Hint("Naiki platform yang bergerak", "Ride across the moving platforms");
                    t.Sliders(2, 2.1f, 5).S(50).CoinWave(8).Check().Slope(46, 9).Coins(6).Turn(90, 40, 14).Coins(9);
                    t.S(20).Boost(37).Jump(18, 24, 24).Coins(7).S(70).Crates(.7f, 5, 3).Turn(-45, 50).Coins(6).Check().Sliders(3, 2.4f, 5).S(44).Coins(6); break;
                case 7:
                    t.W(6).S(40).Coins(7).Turn(60, 40).Coins(7).Turn(-120, 40, 12).Coins(12).Turn(60, 40).Coins(7).W(9).S(40).Check();
                    t.Slope(60, 16).Coins(8).S(24).Turn(330, 30, 16, -13).Coins(20).S(44).Coins(5).Check();
                    t.S(20).Boost(37).Jump(17, 24, 24).Ring().Coins(6).S(66).W(5).S(50).Coins(8).W(9).Turn(40, 50); break;
                case 8:
                    t.S(40).Coins(6).Hint("Lantainya runtuh! Jangan berhenti!", "The floor is falling! Don't stop!").Crumble(5).S(44).CoinWave(8).Check();
                    t.Turn(-80, 42, 14).Coins(8).S(30).Jump(16, 20, 16).Coins(6).S(54).Hammer(.75f, 3).Coins(6).Turn(60, 45).Coins(6).Check();
                    t.Crumble(7).S(40).Coins(5).S(20).Boost(38).Jump(18, 28, 27, 0).Ring().Coins(6).S(74).CoinWave(10); break;
                case 9:
                    t.S(40).Coins(6).Hint("Awas didorong tembok!", "Mind the punching walls!").S(60).Piston(.35f, true, 2.8f).Piston(.75f, false, 2.8f, .5f).CoinWave(10).Check();
                    t.Slope(44, 8).Coins(6).Turn(80, 42, 14).Coins(8).S(24).Boost(37).Jump(17, 24, 24).Coins(7).S(64).Coins(6).Check();
                    t.Sliders(3, 2.4f, 4.6f).S(40).Turn(-80, 42, 14).Coins(8).S(56).Piston(.3f, false, 2.5f).Piston(.7f, true, 2.5f, .4f).CoinWave(8).Jump(16, 20, 15).Coins(5).S(56); break;
                case 10:
                    t.S(30).Rail().S(34).Boost(38, .6f).Loop().Coins(12).S(30).Boost(38, .6f).Loop(9.5f, -11).Coins(12).S(44).Rail(false).CoinWave(6).Check();
                    t.Turn(-70, 45, 14).Coins(8).Crumble(5).S(44).Hammer(.65f, 3).Coins(5).Turn(70, 45, 14).Coins(8).Check();
                    t.S(24).Boost(41).Jump(20, 32, 34, 1).Ring(.45f).Coins(7).S(84).CoinWave(10).Sliders(2, 2.6f, 4.5f).S(40).Coins(5); break;

                // ---------------- Neon City ----------------
                case 11:
                    t.S(40).Coins(6).Hint("Hindari palang berputar", "Dodge the spinning bars").S(56).Sweeper(.6f, 80).CoinWave(8).Check();
                    t.Turn(100, 38, 16).Coins(10).S(24).Boost(37).Jump(17, 25, 25).Ring().Coins(6).S(66).Coins(6).Check();
                    t.Turn(-100, 38, 16).Coins(10).S(60).Sweeper(.35f, -95).Sweeper(.8f, 95).Coins(8).Jump(16, 20, 16).Coins(5).S(54); break;
                case 12:
                    t.Slope(60, 18).Coins(8).S(20).Turn(-360, 28, 18, -15).Coins(22).S(36).Coins(4).Check();
                    t.W(5.5f).S(40).Coins(6).Turn(60, 40).Coins(6).W(9).S(28).Boost(38).Jump(18, 28, 28).Ring().Coins(6).S(72).Coins(6).Check();
                    t.S(40).Hammer(.4f, 2.8f).Hammer(.85f, 2.8f, .5f).Coins(6).Sliders(3, 2.6f, 4.4f).S(44).CoinWave(8); break;
                case 13:
                    t.S(24).Boost(37).Jump(17, 24, 23).Coins(6).S(48).Boost(39).Jump(18, 28, 28).Ring().Coins(6).S(54).Boost(41).Jump(20, 31, 33, 0).Ring().Coins(6).S(80).CoinWave(10).Check();
                    t.Turn(90, 40, 16).Coins(9).Bumps(5, 70, 2).Coins(8).Turn(-90, 40, 16).Coins(9).Check();
                    t.S(56).Sweeper(.35f, 95).Piston(.8f, true, 2.4f).CoinWave(8).Crumble(6).S(44).Coins(5); break;
                case 14:
                    t.S(40).Coins(6).Crumble(6).S(24).W(5).Turn(70, 38).Coins(8).Turn(-70, 38).Coins(8).W(9).S(40).Check();
                    t.S(64).Piston(.2f, true, 2.4f).Piston(.5f, false, 2.4f, .33f).Piston(.8f, true, 2.4f, .66f).CoinWave(10, 2, 2).Check();
                    t.Slope(50, 12).Coins(6).S(24).Boost(39).Jump(18, 28, 30, -2).Ring().Coins(6).S(76).Coins(6).Turn(-60, 45).Coins(6).S(40).Hammer(.5f, 2.6f).S(20); break;
                case 15:
                    t.S(26).Rail().S(34).Boost(38, .6f).Loop().Coins(12).S(24).Rail(false).S(24).Boost(39).Jump(18, 28, 28).Ring().Coins(6).S(76).CoinWave(8).Check();
                    t.Turn(120, 36, 18, 10).Coins(12).S(56).Sweeper(.5f, 100).Coins(6).Turn(-120, 36, 18, -8).Coins(12).Check();
                    t.Sliders(4, 2.7f, 4.2f).S(30).Rail().S(34).Boost(39, .6f).Loop(10.5f, 11).Coins(12).S(40).Rail(false).Coins(5); break;

                // ---------------- Volcano ----------------
                case 16:
                    t.S(36).Coins(6).Jump(15, 18, 14).Coins(5).S(34).Jump(15, 18, 14).Coins(5).S(40).Coins(5).Check();
                    t.Turn(-90, 38, 16).Coins(9).Crumble(8).S(40).Hammer(.6f, 2.6f).Coins(5).Turn(90, 38, 16).Coins(9).Check();
                    t.S(24).Boost(41).Jump(20, 32, 36, 0).Ring().Coins(7).S(84).CoinWave(10).S(50).Sweeper(.5f, 110).Coins(6); break;
                case 17:
                    t.W(6).Slope(50, 14).Coins(7).Turn(180, 30, 16).Coins(12).Slope(50, 12).Coins(7).W(9).S(30).Check();
                    t.S(24).Boost(40).Jump(18, 24, 36, -10).Ring().Coins(7).S(84).Coins(7).Turn(-90, 38, 16).Coins(9).Check();
                    t.Sliders(4, 2.7f, 4).S(40).W(4.5f).S(46).Coins(7).W(9).S(24).Boost(38).Jump(18, 28, 28).Coins(6).S(72); break;
                case 18:
                    t.S(60).Hammer(.25f, 2.6f).Hammer(.55f, 2.6f, .33f).Hammer(.85f, 2.6f, .66f).Coins(9).S(36).Check();
                    t.Turn(80, 38, 16).Coins(8).S(60).Sweeper(.3f, 105).Sweeper(.75f, -105).CoinWave(8).Turn(-80, 38, 16).Coins(8).Check();
                    t.S(64).Piston(.15f, true, 2.2f).Piston(.4f, false, 2.2f, .25f).Piston(.65f, true, 2.2f, .5f).Piston(.9f, false, 2.2f, .75f).CoinWave(10, 2, 2);
                    t.S(24).Boost(41).Jump(20, 32, 35, 0).Ring().Coins(6).S(84).Coins(7); break;
                case 19:
                    t.S(24).Boost(39).Jump(18, 28, 29).Ring().Coins(6).S(44).Boost(39, .8f).S(20).Crumble(8).S(40).Coins(5).Check();
                    t.Slope(60, 18).Coins(7).S(16).Turn(-400, 28, 18, -16).Coins(24).S(40).Coins(5).Check();
                    t.W(5).Sliders(3, 1.6f, 4).S(40).Coins(6).W(9).Turn(80, 40, 16).Coins(8).S(24).Boost(42).Jump(20, 33, 38, 0).Ring().Coins(7).S(90).CoinWave(10); break;
                case 20:
                    t.S(26).Rail().S(34).Boost(39, .6f).Loop().Coins(12).S(28).Boost(39, .6f).Loop(10.5f, -11).Coins(12).S(28).Boost(40, .6f).Loop(11.5f, 12).Coins(12).S(40).Rail(false).Coins(5).Check();
                    t.S(44).Hammer(.3f, 2.5f).Hammer(.8f, 2.5f, .5f).Coins(6).Crumble(8).S(40).Turn(90, 38, 16).Coins(9).S(50).Sweeper(.5f, 115).Coins(6).Check();
                    t.Turn(-90, 38, 16).Coins(9).Sliders(4, 2.7f, 3.8f).S(44).Coins(5).S(24).Boost(39).Jump(18, 28, 28).Coins(6).S(54).Boost(43).Jump(22, 35, 42, 1).Ring(.45f).Coins(8).S(96).CoinWave(12); break;
            }
        }
    }
}
