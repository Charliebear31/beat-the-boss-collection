using System.Collections;
using UnityEngine;

public class MapBirdFlyScript : MonoBehaviour
{
	public string Image1;

	public string Image2;

	private bool Image1Bool;

	public float TravalX;

	public float TravalY;

	private Vector3 MoveBy;

	public float SpawnHeight;

	public float SpawnWidth;

	private Vector3 StartPos;

	public float flapDelay;

	public float TravalTime;

	public float plusOrMinus;

	private void Start()
	{
		Image1Bool = true;
		StartPos = base.transform.position;
		MoveBy = new Vector3(TravalX, TravalY, 0f);
		StartCoroutine(FlapWings(flapDelay));
		StartCoroutine(Fly(TravalTime));
	}

	private void Update()
	{
	}

	protected IEnumerator FlapWings(float Delay)
	{
		while (true)
		{
			yield return new WaitForSeconds(Delay);
			if (Image1Bool)
			{
				Image1Bool = false;
				GHTool.SwitchImageTo(base.gameObject, Image2);
			}
			else
			{
				Image1Bool = true;
				GHTool.SwitchImageTo(base.gameObject, Image1);
			}
		}
	}

	protected IEnumerator Fly(float travalTime)
	{
		while (true)
		{
			Vector3 newStartPos = StartPos;
			float newX = Random.Range((0f - SpawnWidth) / 2f, SpawnWidth / 2f);
			newStartPos.x += newX;
			float newY = Random.Range((0f - SpawnHeight) / 2f, SpawnHeight / 2f);
			newStartPos.y += newY;
			base.transform.position = newStartPos;
			float speed2 = travalTime;
			speed2 += Random.Range(0f - plusOrMinus, plusOrMinus);
			GHTool.MoveBy(base.gameObject, MoveBy, speed2);
			yield return new WaitForSeconds(speed2);
		}
	}
}
