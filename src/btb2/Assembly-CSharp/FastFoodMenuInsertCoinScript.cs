using UnityEngine;

public class FastFoodMenuInsertCoinScript : InsertCoinScript
{
	public GameObject[] fastFoodFoodPrefabs;

	public Transform spawnFoodTransform;

	public override void InsertCoinAction()
	{
		if (GameModel.instance.HasEnoughCoins(coinChargedAmount))
		{
			base.InsertCoinAction();
			if (fastFoodFoodPrefabs != null && fastFoodFoodPrefabs.Length > 0 && spawnFoodTransform != null)
			{
				for (int i = 0; i < 3; i++)
				{
					float angle = 25 * (i - 1);
					Quaternion quaternion = Quaternion.AngleAxis(angle, Vector3.forward);
					GameObject gameObject = WeaponManagerHandler.InstantiateWeapon(fastFoodFoodPrefabs[Random.Range(0, fastFoodFoodPrefabs.Length)]);
					gameObject.transform.position = spawnFoodTransform.transform.position + Vector3.left * (i - 1) * 0.32f;
					GHTool.MoveBy(gameObject, Vector3.forward * -0.54f - Vector3.forward * gameObject.transform.position.z, 0.1f);
					gameObject.rigidbody.AddForce(quaternion * Vector3.up * 100f, ForceMode.Acceleration);
				}
			}
		}
		else
		{
			PlayScene.instance.GetCurrentBoss().PlayNeedCashAction();
		}
	}
}
