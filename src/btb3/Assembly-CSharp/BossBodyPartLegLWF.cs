using UnityEngine;

public class BossBodyPartLegLWF : BossBodyPartLWF
{
	public LWFSprite shoesLWFSprite;

	protected override void Start()
	{
		base.Start();
		Vector3 zero = Vector3.zero;
		zero.z = shoesLWFSprite.transform.position.z;
		shoesLWFSprite.transform.position = body.transform.position + zero;
		shoesLWFSprite.transform.localPosition = new Vector3(shoesLWFSprite.transform.localPosition.x, shoesLWFSprite.transform.localPosition.y, -0.00025f);
	}

	public override void SetClothesColour(Color color)
	{
		base.SetClothesColour(color);
		shoesLWFSprite.GetComponent<Renderer>().material.color = color;
	}

	public void LoadShoes(ShoeID shoesID, BodyPartType bodyPart, int level)
	{
		if (bodyPart == BodyPartType.LeftFoot || bodyPart == BodyPartType.RightFoot)
		{
			if (shoesID == ShoeID.None)
			{
				shoesLWFSprite.GetComponent<Renderer>().material.mainTexture = Resources.Load(string.Concat("LWFSprites/Boss/BlankTextures/", bodyPart, "/", bodyPart, "LWF_sheet")) as Texture2D;
			}
			else
			{
				Texture2D mainTexture = Resources.Load(string.Concat("LWFSprites/Boss/Shoes/", shoesID, "/", shoesID, "_", bodyPart, "_", level, string.Empty)) as Texture2D;
				shoesLWFSprite.gameObject.GetComponent<Renderer>().material.mainTexture = mainTexture;
			}
		}
	}
}
