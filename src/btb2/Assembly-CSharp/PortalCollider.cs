using UnityEngine;

public class PortalCollider : MonoBehaviour
{
	public PortalWeaponScript ps;

	protected void OnCollisionEnter(Collision iCollision)
	{
		if (!(ps == null))
		{
			if (iCollision.gameObject.tag == GHConst.TAG_WALL && (bool)iCollision.gameObject.GetComponent<BoxCollider>() && (ps.GetOtherPortal() == null || Vector3.Distance(ps.GetOtherPortal().transform.position, ps.transform.position) >= 0.9f))
			{
				Vector3 size = iCollision.gameObject.GetComponent<BoxCollider>().size;
				Vector3 position = iCollision.gameObject.transform.position;
				ps.LineUpWithWall(size, position);
				base.rigidbody.isKinematic = true;
				GetComponent<BoxCollider>().isTrigger = true;
			}
			else
			{
				GetComponent<BoxCollider>().isTrigger = true;
				ps.BeforeDestroy();
			}
		}
	}
}
