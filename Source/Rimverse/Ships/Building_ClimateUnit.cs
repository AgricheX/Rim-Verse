using RimWorld;
using UnityEngine;
using Verse;

namespace Rimverse
{
    public class Building_ClimateUnit : Building_TempControl
    {
        private const float RareTickSeconds = 250f / 60f;

        public override void TickRare()
        {
            base.TickRare();
            if (!Spawned || !compPowerTrader.PowerOn)
            {
                return;
            }
            Room room = this.GetRoom();
            if (room == null)
            {
                return;
            }
            float target = compTempControl.TargetTemperature;
            float limit = compTempControl.Props.energyPerSecond * RareTickSeconds;
            float signed = room.Temperature > target ? -limit : limit;
            float change = GenTemperature.ControlTemperatureTempChange(Position, Map, signed, target);
            bool working = !Mathf.Approximately(change, 0f);
            float full = compPowerTrader.Props.PowerConsumption;
            if (working)
            {
                room.Temperature += change;
                compPowerTrader.PowerOutput = -full;
            }
            else
            {
                compPowerTrader.PowerOutput = -full * compTempControl.Props.lowPowerConsumptionFactor;
            }
            compTempControl.operatingAtHighPower = working;
        }
    }
}
