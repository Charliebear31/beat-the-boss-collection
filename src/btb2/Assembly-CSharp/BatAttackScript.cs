using System.Collections;
using UnityEngine;

public class BatAttackScript : StageObjectScript
{
	public AudioClip BatAttackGrowl;

	public Vector3 startposition = new Vector3(0f, 0f, 0f);

	public int currentSpriteID;

	public bool hasReset = true;

	protected override void ClickAction(Vector3 iBeganPos, Vector3 iCurrentPos)
	{
		if (hasReset)
		{
			hasReset = false;
			GHTool.PlaySound(BatAttackGrowl, base.transform.position);
			GetComponent<GHSpriteAnimationScript>().isAnimating = true;
			Vector3[] array = new Vector3[2]
			{
				Vector3.zero,
				Vector3.zero
			};
			BossScript boss = PlayScene.instance.GetBoss();
			switch (Random.Range(1, 2))
			{
			case 1:
			{
				array = GetPaths("BatPath1");
				ref Vector3 reference4 = ref array[0];
				reference4 = base.gameObject.transform.position;
				ref Vector3 reference5 = ref array[1];
				reference5 = boss.head.gameObject.transform.position;
				ref Vector3 reference6 = ref array[5];
				reference6 = boss.head.gameObject.transform.position;
				break;
			}
			case 2:
			{
				array = GetPaths("BatPath2");
				ref Vector3 reference = ref array[0];
				reference = base.gameObject.transform.position;
				ref Vector3 reference2 = ref array[2];
				reference2 = boss.head.gameObject.transform.position;
				ref Vector3 reference3 = ref array[5];
				reference3 = boss.head.gameObject.transform.position;
				break;
			}
			}
			iTween.MoveTo(base.gameObject, iTween.Hash("path", array, "time", 10.3f));
			StartCoroutine(WaitReturn(array[0]));
		}
	}

	private IEnumerator WaitReturn(Vector3 returnPos)
	{
		yield return new WaitForSeconds(Random.Range(5f, 10f));
		Vector3[] returnPath = new Vector3[2]
		{
			base.transform.position,
			returnPos
		};
		iTween.MoveTo(base.gameObject, iTween.Hash("path", returnPath, "time", 5.3f));
		yield return new WaitForSeconds(4.3f);
		GetComponent<GHSpriteAnimationScript>().isAnimating = false;
		GetComponent<tk2dSprite>().spriteId = currentSpriteID;
		hasReset = true;
	}

	public Vector3[] GetPaths(string pathName)
	{
		pathName = pathName.ToLower();
		Vector3[] array = new Vector3[2]
		{
			Vector3.zero,
			Vector3.zero
		};
		if (iTweenPath.paths.ContainsKey(pathName))
		{
			return iTweenPath.GetPath(pathName);
		}
		return null;
	}
}
