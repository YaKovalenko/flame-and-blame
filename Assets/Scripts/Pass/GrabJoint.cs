using UnityEngine;

namespace FlameAndBlame.Pass
{
    public static class GrabJoint
    {
        public static ConfigurableJoint Attach(Grabbable g, Rigidbody anchor)
        {
            var j = g.gameObject.AddComponent<ConfigurableJoint>();
            j.connectedBody = anchor;
            j.autoConfigureConnectedAnchor = false;
            j.anchor = g.gripPoint;
            j.connectedAnchor = Vector3.zero;
            j.breakForce = g.breakForce;
            j.enableCollision = false;
            SetDrives(j, g);
            return j;
        }

        static void SetDrives(ConfigurableJoint j, Grabbable g)
        {
            j.xMotion = j.yMotion = j.zMotion = ConfigurableJointMotion.Free;
            j.angularXMotion = j.angularYMotion = j.angularZMotion = ConfigurableJointMotion.Free;
            j.xDrive = j.yDrive = j.zDrive = new JointDrive { positionSpring = g.followSpring, positionDamper = g.followDamper, maximumForce = g.maxHoldForce };
            j.rotationDriveMode = RotationDriveMode.Slerp;
            j.slerpDrive = new JointDrive { positionSpring = g.rotationSpring, positionDamper = g.rotationDamper, maximumForce = g.maxHoldForce };
        }
    }
}
