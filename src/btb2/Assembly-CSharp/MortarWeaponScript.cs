using UnityEngine;

public class MortarWeaponScript : CannonWeaponScript
{
	protected override void switchDirection()
	{
		tankGun.transform.localPosition += ((!directionFlag) ? Vector3.zero : Vector3.down) * 0.08f;
		directionFlag = !directionFlag;
		Vector3 localScale = tankBody.transform.localScale;
		localScale.x *= -1f;
		tankBody.transform.localScale = localScale;
		localScale = GetComponent<SphereCollider>().center;
		localScale.x *= -1f;
		GetComponent<SphereCollider>().center = localScale;
		initialPosition.x *= -1f;
		driveToPosition.x *= -1f;
		Vector3 position = PlayScene.instance.mainCamera.transform.position;
		position.y = 0f;
		base.transform.position = position + initialPosition;
		Transform transform = tankBody.transform.FindChild("TurretPosition");
		turretRotationPoint.transform.position = transform.position;
		float num = (directionFlag ? 180 : 0);
		tankGun.transform.RotateAround(turretRotationPoint.transform.position, Vector3.forward, num - tankGun.transform.rotation.eulerAngles.z);
		localScale = tankGun.transform.localScale;
		localScale.y *= -1f;
		tankGun.transform.localScale = localScale;
		tankGun.transform.localPosition += ((!directionFlag) ? Vector3.zero : Vector3.up) * 0.08f;
	}
}
