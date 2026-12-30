using GameLabGraz.QuestManager;
using UnityEngine.Scripting;

namespace DAAD.MilkProtein
{
    // QuestManager creates this component by its assembly-qualified name from StudioQuests.xml.
    [Preserve]
    public sealed class StudioProgress : QuestCheck
    {
        private MilkExperimentFlow flow;
        private SubQuest task;

        protected override void InitCheck()
        {
            flow = FindFirstObjectByType<MilkExperimentFlow>();
            task = GetComponent<SubQuest>();
        }

        protected override bool CheckCompliance()
        {
            if (!flow) return false;
            switch (task.QuestData.TranslationKey)
            {
                case "mp_task_optics": return flow.Phase != MP_Phase.Theory;
                case "mp_task_curve": return flow.TrendBuilt;
                case "mp_task_result": return flow.Phase == MP_Phase.Done;
                default: return false;
            }
        }
    }
}
