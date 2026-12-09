namespace SkillDevelo.Common.Helpers
{
    public class Disposer(Action disposer) : IDisposable
    {
        public void Dispose() => disposer();
    }
}

