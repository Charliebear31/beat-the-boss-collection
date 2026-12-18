using UnityEngine;

public class HairDryerWeaponScript : GunWeaponScript
{
	protected override void OnCollisionEnter(Collision collision)
	{
		if (collision.gameObject.tag == "BodyPart")
		{
			Color color = bossHead.GetComponent<tk2dBaseSprite>().color;
			if (color.g > 0.3f)
			{
				color.g -= 0.03f;
			}
			if (color.b > 0.3f)
			{
				color.b -= 0.03f;
			}
			GameController.instance.ghTool.setNewColor(bossHead.GetComponent<tk2dBaseSprite>(), color);
		}
		base.OnCollisionEnter(collision);
	}
}
