using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SpaceRace.Flight;

namespace SpaceRace.Base
{
    /// <summary>Flies rockets on autopilot in the background while the player is still choosing, and remembers how each went.</summary>
    public sealed class Forecast
    {
        private readonly Dictionary<string, DryRun> _known = new Dictionary<string, DryRun>();
        private CancellationTokenSource _stop = new CancellationTokenSource();
        private Task<DryRun>? _going;
        private string _asked = "";

        /// <summary>For the rocket asked about last. Null until it's done.</summary>
        public DryRun? Result => _known.TryGetValue(_asked, out DryRun known) ? known : null;

        public void Ask(Rocket rocket, Contract contract, RocketPlan plan)
        {
            string asked = $"{contract.Id} {plan.FirstStage} {plan.SecondStage} {plan.ComesBack}";
            if (asked == _asked) return;
            Stop();
            _asked = asked;
            if (_known.ContainsKey(asked)) return;
            _stop = new CancellationTokenSource();
            CancellationToken stop = _stop.Token;
            _going = Task.Run(() => DryRun.Fly(rocket, contract, stop), stop);
        }

        /// <summary>True once, when the answer comes in.</summary>
        public bool JustFinished()
        {
            if (_going == null || !_going.IsCompleted) return false;
            _known[_asked] = _going.GetAwaiter().GetResult();
            _going = null;
            return true;
        }

        public void Stop()
        {
            _stop.Cancel();
            _going = null;
        }
    }
}
