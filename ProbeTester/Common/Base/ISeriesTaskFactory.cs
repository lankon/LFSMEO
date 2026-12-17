namespace ProbeTester.Base
{
    public interface ISeriesTaskFactory
    {
        #region Initialize

        IF_BaseTask CreateGoHome(IBaseTaskDependence deps, IF_StateControl stateControl);

        #endregion

        #region Load

        IF_BaseTask CreateGoSafePos(IBaseTaskDependence deps, IF_StateControl stateControl);

        #endregion

        #region Scan

        IF_BaseTask CreateGotoFirstScanPos(IBaseTaskDependence deps, IF_StateControl stateControl);

        #endregion

        #region Probing

        IF_BaseTask CreateGotoFirstPos(IBaseTaskDependence deps, IF_StateControl stateControl);

        #endregion
    }
}
