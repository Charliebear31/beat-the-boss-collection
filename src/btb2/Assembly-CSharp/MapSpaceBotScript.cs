using System.Collections;
using UnityEngine;

public class MapSpaceBotScript : MonoBehaviour
{
	public string[] pathNames;

	public float[] tweenTimes;

	private string pathName;

	private float tweenTime;

	public tk2dSprite boosters;

	private bool purchesed;

	protected void Start()
	{
		Boosters(turnOn: false);
		StartCoroutine(TweenEnum());
	}

	private void PickPathAndTime()
	{
		int num = Random.Range(0, pathNames.Length);
		pathName = pathNames[num];
		tweenTime = tweenTimes[num];
	}

	private void FixTweenerLocation()
	{
		Vector3[] path = iTweenPath.GetPath(pathName);
		Vector3 zero = Vector3.zero;
		zero = path[0] - base.transform.position;
		zero.z = 0f;
		float z = base.transform.position.z;
		for (int i = 0; i < path.Length; i++)
		{
			ref Vector3 reference = ref path[i];
			reference = path[i] - zero;
			path[i].z = z;
			iTweenPath.paths[pathName.ToLower()].nodes[i] = path[i];
		}
	}

	private IEnumerator TweenEnum()
	{
		tk2dSprite botImage = GetComponent<tk2dSprite>();
		while (true)
		{
			if (!purchesed && (bool)botImage && botImage.color.a == 1f)
			{
				purchesed = true;
			}
			if (purchesed)
			{
				PickPathAndTime();
				FixTweenerLocation();
				Boosters(turnOn: true);
				iTween.MoveTo(base.gameObject, iTween.Hash("path", iTweenPath.GetPath(pathName), "time", tweenTime, "easetype", iTween.EaseType.linear));
				int waitTime = Random.Range(3, 10);
				yield return new WaitForSeconds(tweenTime);
				Boosters(turnOn: false);
				yield return new WaitForSeconds(waitTime);
			}
			else
			{
				yield return new WaitForSeconds(3f);
			}
		}
	}

	private void Boosters(bool turnOn)
	{
		Color color = boosters.color;
		ParticleEmitter[] componentsInChildren = GetComponentsInChildren<ParticleEmitter>();
		if (turnOn)
		{
			color.a = 1f;
			ParticleEmitter[] array = componentsInChildren;
			foreach (ParticleEmitter particleEmitter in array)
			{
				particleEmitter.emit = true;
			}
		}
		else
		{
			color.a = 0f;
			ParticleEmitter[] array2 = componentsInChildren;
			foreach (ParticleEmitter particleEmitter2 in array2)
			{
				particleEmitter2.emit = false;
			}
		}
		boosters.color = color;
	}
}
