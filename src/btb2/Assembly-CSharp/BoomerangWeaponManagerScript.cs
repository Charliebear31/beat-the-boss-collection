using System;
using UnityEngine;

public class BoomerangWeaponManagerScript : WeaponManager
{
	private int currentImageCount;

	protected override WeaponScript CreateWeapon(GameObject iTouchedGO, Vector3 iBeganPos, Vector3 iEndedPos, float iLaunchForce, TouchType iTouchType)
	{
		WeaponScript weaponScript = null;
		int num = GetWeaponLevel();
		bool flag = false;
		if (currentWeaponCount < maximumCount[num] || !maxCountPreventsCreation)
		{
			flag = true;
		}
		if (flag && currentWeaponCount >= maximumCount[num] && !maxCountPreventsCreation && weaponPrefab.GetComponent<WeaponScript>() != null)
		{
			WeaponManagerHandler.RemoveWeaponGO(weaponID, weaponPrefab.GetComponent<WeaponScript>().destroyTime);
			currentWeaponCount--;
		}
		if (flag)
		{
			GameObject gameObject = null;
			gameObject = ((!registerWeapon) ? (UnityEngine.Object.Instantiate(weaponPrefab) as GameObject) : WeaponManagerHandler.InstantiateWeapon(weaponPrefab));
			if (gameObject != null)
			{
				weaponScript = gameObject.GetComponent<WeaponScript>();
				WeaponScript weaponScript2 = weaponScript;
				weaponScript2.destroyWeaponDelegate = (WeaponScript.DestroyWeaponDelegate)Delegate.Combine(weaponScript2.destroyWeaponDelegate, new WeaponScript.DestroyWeaponDelegate(DestroyWeaponHandler));
				currentWeaponCount++;
				weaponScript.InitWeaponScript(iTouchedGO, iEndedPos, (WeaponLevel)GetWeaponLevel());
				gameObject.transform.position = iBeganPos;
				Vector3 forward = PlayScene.instance.GetCurrentBoss().head.transform.position - gameObject.transform.position;
				Quaternion rotation = Quaternion.LookRotation(forward, new Vector3(0f, 0f, -1f));
				rotation.x = 0f;
				rotation.y = 0f;
				gameObject.transform.rotation = rotation;
				Vector3[] array = new Vector3[2]
				{
					Vector3.zero,
					Vector3.zero
				};
				string iNewSpriteName = "Boomerang" + (currentImageCount + 1);
				currentImageCount++;
				if (currentImageCount > GetWeaponLevel() + 1)
				{
					currentImageCount = 0;
				}
				GHTool.ChangeSprite(gameObject, iNewSpriteName);
				array = GetPaths("BoomerangPath_1");
				GameObject[] nodes = gameObject.GetComponent<BoomerangWeaponScript>().nodes;
				array[0] = iBeganPos;
				for (int i = 0; i < nodes.Length; i++)
				{
					ref Vector3 reference = ref array[i + 1];
					reference = nodes[i].gameObject.transform.position;
				}
				ref Vector3 reference2 = ref array[2];
				reference2 = PlayScene.instance.GetCurrentBoss().head.transform.position;
				ref Vector3 reference3 = ref array[6];
				reference3 = PlayScene.instance.GetCurrentBoss().head.transform.position;
				gameObject.GetComponent<AutoRotateScript>().RotateFlag = true;
				iTween.MoveTo(gameObject.gameObject, iTween.Hash("path", array, "time", 3f, "easetype", iTween.EaseType.linear));
			}
		}
		return weaponScript;
	}

	public Vector3[] GetPaths(string pathName)
	{
		pathName = pathName.ToLower();
		if (iTweenPath.paths.ContainsKey(pathName))
		{
			return iTweenPath.GetPath(pathName);
		}
		return null;
	}
}
