using System.Collections;
using UnityEngine;

public class HighSchoolChalkStickScript : StageObjectScript
{
	public Transform TipTran;

	public GameObject ChalkPSPrefab;

	protected GameObject ChalkPSGO;

	protected ParticleSystem ChalkPS;

	public GameObject dragger;

	protected DraggableObject dragScript;

	protected bool IsBeingDragged;

	protected Vector3 startingPos;

	protected Vector3 startingRot;

	public float tweenTime = 1f;

	protected float chalkBoardBoundLeft = -1.05f;

	protected float chalkBoardBoundRight = 0.935f;

	protected float chalkBoardBoundBottom = -0.25f;

	protected float chalkBoardBoundTop = 0.35f;

	private int chalkPSMax = 2000;

	protected override void Start()
	{
		base.Start();
		if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			chalkPSMax = 5000;
		}
		if (GameModel.screenRatio == ScreenRatio.iPad)
		{
			chalkBoardBoundBottom = -0.6f;
			chalkBoardBoundTop = 0.03f;
		}
		startingPos = base.transform.localPosition;
		startingPos.z = 1f;
		startingRot = new Vector3(0f, 0f, 90f);
		base.rigidbody.isKinematic = true;
		if (dragger != null)
		{
			dragScript = dragger.GetComponent<DraggableObject>();
		}
		if (ChalkPSPrefab != null)
		{
			ChalkPSGO = Object.Instantiate(ChalkPSPrefab) as GameObject;
			if (ChalkPSGO != null)
			{
				ChalkPSGO.transform.position = TipTran.position;
				ChalkPSGO.transform.parent = base.gameObject.transform;
				ChalkPS = ChalkPSGO.GetComponent<ParticleSystem>();
			}
			if (ChalkPS != null)
			{
				ChalkPS.enableEmission = false;
			}
		}
	}

	protected override void Update()
	{
		base.Update();
		if (IsBeingDragged)
		{
			if (dragScript.isBeingDragged)
			{
				OnDragMoved();
				return;
			}
			IsBeingDragged = false;
			OnDragEnd();
		}
		else if (dragScript.isBeingDragged)
		{
			IsBeingDragged = true;
			OnDragBegin();
		}
	}

	protected virtual void OnDragBegin()
	{
		ChalkPS.enableEmission = true;
		base.rigidbody.isKinematic = false;
		GHTool.RotateTo(iPosition: new Vector3(0f, 0f, 45f), iGameObject: base.gameObject, iDuration: 0.5f);
	}

	protected virtual void OnDragMoved()
	{
		GHTool.RotateTo(iPosition: new Vector3(0f, 0f, 45f), iGameObject: base.gameObject, iDuration: 0.1f);
		if (TipTran.position.x < chalkBoardBoundLeft || TipTran.position.x > chalkBoardBoundRight || TipTran.position.y < chalkBoardBoundBottom || TipTran.position.y > chalkBoardBoundTop)
		{
			ChalkPS.enableEmission = false;
			return;
		}
		ChalkPS.enableEmission = true;
		if (ChalkPS.particleCount >= chalkPSMax)
		{
			int num = ChalkPS.particleCount - chalkPSMax;
			ParticleSystem.Particle[] array = new ParticleSystem.Particle[ChalkPS.particleCount];
			ChalkPS.GetParticles(array);
			for (int i = 0; i < num; i++)
			{
				array[i].lifetime = 0.1f;
			}
			ChalkPS.SetParticles(array, ChalkPS.particleCount);
			if (GameModel.instance.GetObjectiveInfo(ObjectiveID.Objective7).objectiveState == ObjectiveState.Showing && ChalkPS.enableEmission && ChalkPS.particleCount > chalkPSMax)
			{
				GameModel.instance.CompleteObjective(ObjectiveID.Objective7);
			}
		}
	}

	protected virtual void OnDragEnd()
	{
		base.rigidbody.isKinematic = true;
		GHTool.MoveTo(base.gameObject, startingPos, tweenTime);
		GHTool.RotateTo(base.gameObject, startingRot, tweenTime);
		ChalkPS.enableEmission = false;
	}

	protected IEnumerator DelaySetToKinematic()
	{
		yield return new WaitForSeconds(tweenTime);
		base.rigidbody.isKinematic = true;
	}

	public void FadeOutPS()
	{
		if (ChalkPS.particleCount > 0)
		{
			ChalkPS.gravityModifier = 0.03f;
			StartCoroutine(DelayChalkStick());
			ParticleSystem.Particle[] array = new ParticleSystem.Particle[ChalkPS.particleCount];
			ChalkPS.GetParticles(array);
			for (int i = 0; i < ChalkPS.particleCount; i++)
			{
				array[i].lifetime = 2f;
			}
			ChalkPS.SetParticles(array, ChalkPS.particleCount);
		}
	}

	private IEnumerator DelayChalkStick()
	{
		yield return new WaitForSeconds(0.1f);
		ChalkPS.gravityModifier = 0f;
	}

	private IEnumerator DelayResetPos()
	{
		yield return new WaitForSeconds(tweenTime);
		GHTool.MoveTo(base.gameObject, startingPos, tweenTime / 2f);
	}
}
