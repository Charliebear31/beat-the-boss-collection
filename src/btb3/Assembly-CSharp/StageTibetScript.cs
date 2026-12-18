using System.Collections;
using UnityEngine;

public class StageTibetScript : StageScript
{
	public StageObjectLWFScript[] BirdLWF;

	public StageObjectLWFScript[] FishLWF;

	public BackgroundNPCLWFScript[] NPCs;

	public GameObject stageObjectPlatform;

	protected Vector3 POS_IPAD_PLATFORM = new Vector3(0f, -0.903f, -0.1f);

	protected Vector3 orgScaleBird = GHConst.LWF_SPRITE_SCALE;

	protected Vector3 orgScaleFish = GHConst.LWF_SPRITE_SCALE;

	protected float chanceYouAreChrisLaptin = 0.005f;

	protected override void Awake()
	{
		base.Awake();
		if (GameModel.IsIPad())
		{
			stageObjectPlatform.transform.localPosition = POS_IPAD_PLATFORM;
		}
		int num = Random.Range(1, 4);
		int num2 = Random.Range(1, 4);
		if (num == num2)
		{
			num2 = num switch
			{
				1 => 3, 
				2 => 1, 
				_ => 2, 
			};
		}
		if (GameModel.IsLowEndDevice())
		{
			NPCs[0].gameObject.SetActive(value: false);
			NPCs[1].gameObject.SetActive(value: false);
			return;
		}
		if (NPCs[0] != null)
		{
			NPCs[0].lwfSprite.animationTextureFolder = "LWFSprites/Stage/Tibet/Tibetan" + num + "/";
		}
		if (NPCs[1] != null)
		{
			NPCs[1].lwfSprite.animationTextureFolder = "LWFSprites/Stage/Tibet/Tibetan" + num2 + "/";
		}
		if (Random.value < chanceYouAreChrisLaptin)
		{
			NPCs[1].lwfSprite.animationTextureFolder = "LWFSprites/Stage/BackgroundNPC/NPC1/";
		}
	}

	protected override void Start()
	{
		base.Start();
		StartCoroutine("PlayRandomBirdLWF");
		StartCoroutine("PlayRandomFishLWF");
	}

	private IEnumerator PlayRandomBirdLWF()
	{
		if (BirdLWF.Length != 0)
		{
			if (BirdLWF[0] != null)
			{
				orgScaleBird = BirdLWF[0].transform.localScale;
			}
			while (base.gameObject.activeSelf)
			{
				yield return new WaitForSeconds(Random.Range(10f, 15f));
				int index = Random.Range(0, BirdLWF.Length);
				BirdLWF[index].transform.localScale = orgScaleBird * Random.Range(0.8f, 1.2f);
				BirdLWF[index].PlayAnimation();
			}
		}
	}

	private IEnumerator PlayRandomFishLWF()
	{
		if (FishLWF.Length != 0)
		{
			if (FishLWF[0] != null)
			{
				orgScaleFish = FishLWF[0].transform.localScale;
			}
			while (base.gameObject.activeSelf)
			{
				yield return new WaitForSeconds(Random.Range(8f, 12f));
				int index = Random.Range(0, FishLWF.Length);
				FishLWF[index].PlayAnimation();
			}
		}
	}
}
