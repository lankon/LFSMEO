using ProbeTester.Base;
using ProbeTester.Series.VFP.Logic;

namespace ProbeTester.Series.VFP
{
    internal sealed class VFPTaskFactory : ISeriesTaskFactory
    {
        public IF_BaseTask CreateGoHome(IBaseTaskDependence deps, IF_StateControl stateControl)
        {
            return new SubTask_GoHome_VFP(deps, stateControl);
        }

        public IF_BaseTask CreateGoSafePos(IBaseTaskDependence deps, IF_StateControl stateControl)
        {
            return new SubTask_GoSafePos_VFP(deps, stateControl);
        }

        public IF_BaseTask CreateGotoFirstScanPos(IBaseTaskDependence deps, IF_StateControl stateControl)
        {
            return new SubTask_GotoFirstScanPos_VFP(deps, stateControl);
        }

        public IF_BaseTask CreateGotoFirstPos(IBaseTaskDependence deps, IF_StateControl stateControl)
        {
            return new SubTask_GotoFirstPos_VFP(deps, stateControl);
        }
    }
}
