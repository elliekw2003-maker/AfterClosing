using System.Collections.Generic;
using UnityEngine;

namespace AfterClosing.VillagePowerTarget
{
    [CreateAssetMenu(
        fileName = "VillagePowerMaterialPalette",
        menuName = "After Closing/Visual Targets/Village Power Material Palette")]
    public sealed class VillagePowerMaterialPalette : ScriptableObject
    {
        [SerializeField] private Material villageWall;
        [SerializeField] private Material villageWood;
        [SerializeField] private Material villageMetal;
        [SerializeField] private Material cableOff;
        [SerializeField] private Material cableOn;
        [SerializeField] private Material windowOff;
        [SerializeField] private Material windowOn;
        [SerializeField] private Material generatorOff;
        [SerializeField] private Material generatorOn;
        [SerializeField] private Material elevatorIndicatorOff;
        [SerializeField] private Material elevatorIndicatorOn;

        public Material VillageWall => villageWall;
        public Material VillageWood => villageWood;
        public Material VillageMetal => villageMetal;
        public Material CableOff => cableOff;
        public Material CableOn => cableOn;
        public Material WindowOff => windowOff;
        public Material WindowOn => windowOn;
        public Material GeneratorOff => generatorOff;
        public Material GeneratorOn => generatorOn;
        public Material ElevatorIndicatorOff => elevatorIndicatorOff;
        public Material ElevatorIndicatorOn => elevatorIndicatorOn;

        public void Configure(
            Material wall,
            Material wood,
            Material metal,
            Material cableOffMaterial,
            Material cableOnMaterial,
            Material windowOffMaterial,
            Material windowOnMaterial,
            Material generatorOffMaterial,
            Material generatorOnMaterial,
            Material elevatorOffMaterial,
            Material elevatorOnMaterial)
        {
            villageWall = wall;
            villageWood = wood;
            villageMetal = metal;
            cableOff = cableOffMaterial;
            cableOn = cableOnMaterial;
            windowOff = windowOffMaterial;
            windowOn = windowOnMaterial;
            generatorOff = generatorOffMaterial;
            generatorOn = generatorOnMaterial;
            elevatorIndicatorOff = elevatorOffMaterial;
            elevatorIndicatorOn = elevatorOnMaterial;
        }

        public bool Validate(out string reason)
        {
            var missing = new List<string>();
            AddIfMissing(missing, villageWall, nameof(villageWall));
            AddIfMissing(missing, villageWood, nameof(villageWood));
            AddIfMissing(missing, villageMetal, nameof(villageMetal));
            AddIfMissing(missing, cableOff, nameof(cableOff));
            AddIfMissing(missing, cableOn, nameof(cableOn));
            AddIfMissing(missing, windowOff, nameof(windowOff));
            AddIfMissing(missing, windowOn, nameof(windowOn));
            AddIfMissing(missing, generatorOff, nameof(generatorOff));
            AddIfMissing(missing, generatorOn, nameof(generatorOn));
            AddIfMissing(missing, elevatorIndicatorOff, nameof(elevatorIndicatorOff));
            AddIfMissing(missing, elevatorIndicatorOn, nameof(elevatorIndicatorOn));

            if (missing.Count > 0)
            {
                reason = "Missing materials: " + string.Join(", ", missing);
                return false;
            }

            if (cableOff == cableOn || windowOff == windowOn ||
                generatorOff == generatorOn || elevatorIndicatorOff == elevatorIndicatorOn)
            {
                reason = "Each Off/On material pair must use distinct assets.";
                return false;
            }

            reason = string.Empty;
            return true;
        }

        private static void AddIfMissing(ICollection<string> missing, Object value, string fieldName)
        {
            if (value == null)
            {
                missing.Add(fieldName);
            }
        }
    }
}
