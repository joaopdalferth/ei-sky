namespace EiSky;

// Tick once per second during sign-in. Never synthesize keys or confirm setup.
public sealed class Startup
{
    public enum Step { Wait, Launch, Show, Ready, Setup, Failed, Stop }
    int elapsed, attempts, stable;
    bool requestedBar;
    public Step Tick(bool cancelled, bool unlocked, bool running, bool setup)
    {
        if(cancelled)return Step.Stop;
        if(!unlocked)return Step.Wait;
        if(running)
        {
            if(++stable<5)return Step.Wait;
            if(!setup)return Step.Ready;
            if(requestedBar)return Step.Setup;
            // The last tutorial screen may ask the user to show Skydive.
            // Request the bar once, never click through any prompts.
            requestedBar=true;
            stable=0;
            return Step.Show;
        }
        stable=0;
        if(elapsed++ % 20!=0)return Step.Wait;
        return attempts++<3 ? Step.Launch : Step.Failed;
    }
}
