using System.Collections.Generic;
using UnityEngine;

public class AquariumWaterPhysicsScript : MonoBehaviour
{
	protected float waveUpdateFrequency = 5f;

	protected float waveForce = 2f;

	protected float waveForceVariance = 1f;

	protected float waveTorque = 10f;

	protected float waterDrag = 0.2f;

	protected float waveDirection = 1f;

	public List<Rigidbody> rigidBodies { get; private set; }

	protected void Awake()
	{
		rigidBodies = new List<Rigidbody>();
	}

	protected void Start()
	{
		PlaySceneController.SetGravity(0f);
		BossScript.SetBossStandable(canStand: false);
		BossScript boss = PlayScene.instance.GetBoss();
		Rigidbody[] array = null;
		if (boss != null)
		{
			array = boss.GetComponentsInChildren<Rigidbody>();
		}
		if (array != null)
		{
			Rigidbody[] array2 = array;
			foreach (Rigidbody rigidbody in array2)
			{
				rigidbody.drag = 2f;
			}
		}
		InvokeRepeating("ApplyRandomDirectionalForce", waveUpdateFrequency, waveUpdateFrequency);
	}

	protected void OnTriggerEnter(Collider iCollider)
	{
		Rigidbody component = iCollider.GetComponent<Rigidbody>();
		if (component != null)
		{
			rigidBodies.Add(component);
			component.drag = waterDrag;
			component.angularDrag = waterDrag;
		}
	}

	protected void ApplyRandomDirectionalForce()
	{
		Vector3 vector = new Vector3(waveDirection * waveForce, 0f, 0f);
		waveDirection *= -1f;
		for (int num = rigidBodies.Count - 1; num >= 0; num--)
		{
			if (rigidBodies[num] != null)
			{
				Vector3 force = vector + new Vector3(Random.Range(0f - waveForceVariance, waveForceVariance), Random.Range(0f - waveForceVariance, waveForceVariance), 0f);
				rigidBodies[num].AddForce(force, ForceMode.Acceleration);
				rigidBodies[num].AddTorque(new Vector3(0f, 0f, Random.Range(0f - waveTorque, waveTorque)), ForceMode.Acceleration);
			}
			else
			{
				rigidBodies.RemoveAt(num);
			}
		}
	}

	protected void OnDestroy()
	{
		if (PlayScene.instance.GetCurrentStageID() != StageID.Aquarium)
		{
			PlaySceneController.SetGravity(9.8f);
			BossScript.SetBossStandable(canStand: true);
		}
	}
}
