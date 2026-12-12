$ErrorActionPreference = 'Stop'
$source = Get-Content "$PSScriptRoot/../src/Trial.cs" -Raw
Add-Type -TypeDefinition ($source + @'
namespace HamIronman {
    public static class Checks {
        static void Expect(bool ok, string test) {
            if (!ok) throw new Exception(test);
        }
        public static void Run() {
            var trial = new Trial(900);
            trial.Observe(900, null, 12, false, false, false);
            trial.Observe(901, 1, 12, false, false, false);
            trial.Observe(1200, 1, 12, false, false, false);
            Expect(trial.Turns == 300 && trial.Areas == 1 && trial.Result == Outcome.Active, "distinct local areas");
            trial.Observe(1200, 2, 11, false, false, false);
            trial.Observe(1201, 3, 12, false, false, false);
            trial.Abandon();
            Expect(trial.Result == Outcome.Completed && trial.Turns == 301, "complete after turn goal");
            foreach (var fail in new[] {Outcome.Dead, Outcome.Crafted, Outcome.Home, Outcome.TooMany, Outcome.Abandoned, Outcome.Completed}) {
                trial = new Trial(100);
                for (int i = 1; i <= 3; i++) trial.Observe(396 + i, i, 12, false, false, false);
                Expect(trial.Result == Outcome.Active && trial.Turns == 299, "areas before turn goal");
                if (fail == Outcome.Abandoned) trial.Abandon();
                trial.Observe(400, 3, fail == Outcome.TooMany ? 13 : 12, fail == Outcome.Home, fail == Outcome.Crafted, fail == Outcome.Dead);
                trial.Observe(410, 4, 0, false, false, false);
                Expect(trial.Result == fail && trial.Areas == 3, "terminal state " + fail);
            }
        }
    }
}
'@)
[HamIronman.Checks]::Run()
'PASS Ham Ironman'
