using System;
using Snowlift;

// Standalone console checks: compile this file with WelcomeGuideFlow.cs only.
internal static class WelcomeGuideFlowChecks
{
    static int checks;

    static GuideFacts Facts(long tick = 0, bool arrival = false, bool sale = false,
        bool upgraded = false, bool descent = false, bool project = false, bool career = true)
        => new GuideFacts(tick, arrival, sale, upgraded, descent, project, career);

    static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception(name);
        checks++;
        Console.WriteLine("PASS " + name);
    }

    static GuideCue Cue(GuideFacts facts, bool started = true, bool dismissed = false,
        bool officeSeen = false) => WelcomeGuideFlow.Evaluate(facts, started, dismissed, officeSeen);

    static bool Is(GuideCue cue, GuideStage stage, GuideAction action)
        => cue.Visible && cue.Stage == stage && cue.Action == action &&
            !string.IsNullOrEmpty(cue.Title) && !string.IsNullOrEmpty(cue.Text) &&
            !string.IsNullOrEmpty(cue.Button) && !string.IsNullOrEmpty(cue.Progress);

    static void Main()
    {
        Check(Is(Cue(Facts(), started: false), GuideStage.Welcome, GuideAction.Start), "welcome waits for acceptance");
        Check(Is(Cue(Facts()), GuideStage.Arrival, GuideAction.Parking), "first arrival not assumed");
        Check(Is(Cue(Facts(200, arrival: true)), GuideStage.FirstSale, GuideAction.Tickets), "arrival triggers first receipt guidance");
        Check(Is(Cue(Facts(240, arrival: true, sale: true)), GuideStage.Upgrade, GuideAction.Upgrade), "real sale unlocks upgrade cue");
        Check(Is(Cue(Facts(749, arrival: true)), GuideStage.FirstSale, GuideAction.Tickets), "no premature claim of receipts");
        Check(Is(Cue(Facts(750, arrival: true)), GuideStage.Upgrade, GuideAction.Upgrade), "first sale wait has useful fallback");
        Check(Is(Cue(Facts(750)), GuideStage.Upgrade, GuideAction.Upgrade), "even stalled arrivals do not block upgrade guidance");
        Check(Is(Cue(Facts(360, upgraded: true)), GuideStage.FirstDescent, GuideAction.Lift), "independent purchase skips earlier prompts");
        Check(Is(Cue(Facts(360, descent: true)), GuideStage.Upgrade, GuideAction.Upgrade), "descent alone does not count as purchase");
        Check(Is(Cue(Facts(900, upgraded: true, descent: true)), GuideStage.NextProject, GuideAction.Office), "real purchase and descent enable project discovery");
        Check(Is(Cue(Facts(4499, upgraded: true)), GuideStage.FirstDescent, GuideAction.Lift), "descent guidance remains linked to fact");
        Check(Is(Cue(Facts(4500, upgraded: true)), GuideStage.NextProject, GuideAction.Office), "slow descent gets exploration fallback");
        Check(Is(Cue(Facts(5400)), GuideStage.NextProject, GuideAction.Office), "late exploration fallback needs no fabricated achievement");
        Check(Is(Cue(Facts(5400), officeSeen: true), GuideStage.Complete, GuideAction.Finish), "office discovery enables optional completion");
        Check(Is(Cue(Facts(1200, project: true)), GuideStage.Complete, GuideAction.Finish), "already opened project skips discovery");
        Check(!Cue(Facts(), dismissed: true).Visible, "dismiss prevents resurfacing");
        Check(!Cue(Facts(7200, sale: true, upgraded: true), dismissed: true).Visible, "dismiss persists over later facts");
        Check(!Cue(Facts(career: false)).Visible, "trial or old career excluded");
        Check(!Cue(Facts(9000), started: false).Visible, "unaccepted guide also expires at five minutes");
        Check(Cue(Facts(8999)).Visible && !Cue(Facts(9000)).Visible, "five minutes exact boundary");
        var savedFacts = Facts(4000, arrival: true, sale: true, upgraded: true);
        var before = Cue(savedFacts);
        var after = Cue(savedFacts);
        Check(before.Stage == after.Stage && before.Action == after.Action && before.Text == after.Text,
            "resume from observed facts is deterministic");
        Check(WelcomeGuideFlow.ElapsedTicks(9000,0)==9000, "unaccepted binding keeps elapsed time");
        Check(WelcomeGuideFlow.ElapsedTicks(15000,6000)==9000, "manually resumed welcome has its own deadline");
        Check(WelcomeGuideFlow.ObservesMap(GuideAction.Parking) && WelcomeGuideFlow.ObservesMap(GuideAction.Tickets) &&
            WelcomeGuideFlow.ObservesMap(GuideAction.Lift), "observation actions stay on the map");
        Check(!WelcomeGuideFlow.ObservesMap(GuideAction.Upgrade) && !WelcomeGuideFlow.ObservesMap(GuideAction.Office),
            "only necessary project and upgrade actions navigate to real service sheets");
        Check(WelcomeGuideFlow.HasWorldTarget(GuideAction.Upgrade) && WelcomeGuideFlow.HasWorldTarget(GuideAction.Office) &&
            !WelcomeGuideFlow.HasWorldTarget(GuideAction.Start) && !WelcomeGuideFlow.HasWorldTarget(GuideAction.Finish), "world anchors only for real places");
        Check(Cue(Facts(240, arrival:true, sale:true)).Title.Contains("vendu") &&
            !Cue(Facts(750)).Title.Contains("vendu"), "purchase advice celebrates only a real sale");
        Check(Cue(Facts(900,upgraded:true,descent:true)).Title.Contains("descente") &&
            !Cue(Facts(5400)).Title.Contains("descente"), "first descent celebration uses observed facts only");
        var choice = Cue(Facts(240, arrival:true, sale:true));
        Check(!choice.Text.Contains("slalom") && !choice.Text.Contains("12") &&
            !choice.Button.Contains("slalom") && !choice.Text.Contains("pièces"),
            "upgrade stage offers choice, not a demanded purchase or price");
        Console.WriteLine("Guide flow: " + checks + " checks passed.");
    }
}