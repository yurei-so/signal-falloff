using Sandbox.ModAPI;
using VRage.Game.ModAPI;
using VRageMath;

namespace SignalFalloff
{
    // Presentation-neutral snapshot consumed by Sensor Vision apps. Keep game
    // queries here so renderers never need to discover their own sensor state.
    internal struct SensorVisionFrameModel
    {
        public bool HasController;
        public double SpeedMetersPerSecond;
        public bool HasSurfaceAltitude;
        public double SurfaceAltitudeMeters;
        public bool HasGravity;
        public Vector3D GravityDirectionInView;
    }

    internal static class SensorVisionFrameModelBuilder
    {
        public static SensorVisionFrameModel Capture(MatrixD cameraMatrix)
        {
            var model = new SensorVisionFrameModel();
            IMyShipController controller =
                MyAPIGateway.Session.ControlledObject as IMyShipController;
            if (controller == null)
                return model;

            model.HasController = true;
            model.SpeedMetersPerSecond = controller.GetShipSpeed();
            double altitude;
            if (controller.TryGetPlanetElevation(
                Sandbox.ModAPI.Ingame.MyPlanetElevation.Surface,
                out altitude))
            {
                model.HasSurfaceAltitude = true;
                model.SurfaceAltitudeMeters = altitude;
            }

            Vector3D gravity = controller.GetTotalGravity();
            if (gravity.LengthSquared() < 0.000001d)
                return model;

            Vector3D worldUp = -Vector3D.Normalize(gravity);
            model.HasGravity = true;
            model.GravityDirectionInView = new Vector3D(
                Vector3D.Dot(cameraMatrix.Right, worldUp),
                Vector3D.Dot(cameraMatrix.Up, worldUp),
                Vector3D.Dot(cameraMatrix.Forward, worldUp));
            return model;
        }
    }
}
