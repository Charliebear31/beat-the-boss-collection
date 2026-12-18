using System;
using System.Collections;
using LWF;
using LWF.CombinedMeshRenderer;
using LWF.Format;
using LWF.UnityRenderer;
using UnityEngine;

public class LWFSprite : MonoBehaviour
{
	public delegate void LWFAnimationCompleteDelegate(int startFrame, int endFrame);

	public string animationBytesPath;

	public string animationTextureFolder;

	public bool loadOnStart = true;

	public bool playOnStart = true;

	public global::LWF.LWF lwf;

	public LWF.CombinedMeshRenderer.Factory factory;

	public string lwfName;

	public Mesh[] meshes;

	protected int frameNo;

	protected float changeFrameTimer;

	protected float changeFrameTime = 0.1f;

	protected bool isPlaying;

	protected bool isLooping;

	protected bool isPlayOnce;

	protected int startFrame;

	protected int endFrame;

	private float spriteXYScale = 0.0032f;

	private float spriteZScale = 1E-05f;

	public LWFAnimationCompleteDelegate animationCompleteDelegate;

	protected bool completionDelegateCalled = true;

	private bool initialized;

	public int currentFrame { get; private set; }

	private void Start()
	{
		Vector3 localScale = new Vector3(spriteXYScale, spriteXYScale, spriteZScale);
		base.gameObject.transform.localScale = localScale;
		if (loadOnStart)
		{
			Initialize();
		}
	}

	public bool Initialize()
	{
		if (initialized)
		{
			return initialized;
		}
		Load(animationBytesPath, animationTextureFolder, string.Empty);
		SetTickRateToDefault();
		InitializeAllMeshes();
		if (playOnStart)
		{
			isPlaying = true;
			PlayClipOnce(0, meshes.Length - 1);
		}
		else
		{
			frameNo = 0;
			isPlaying = false;
			UpdateLWF();
		}
		initialized = true;
		return initialized;
	}

	public virtual bool Load(string path, string texturePrefix = "", string fontPrefix = "", float zOffset = 0f, float zRate = 1f, int renderQueueOffset = 0, int cachingFrames = 0, Camera camera = null, Func<string, byte[]> lwfDataLoader = null, Func<string, Texture2D> textureLoader = null, Action<Texture2D> textureUnloader = null)
	{
		lwfName = path;
		if (camera == null)
		{
			camera = Camera.main;
		}
		Data data = ResourceCache.SharedInstance().LoadLWFData(lwfName, lwfDataLoader);
		if (data == null || !data.Check())
		{
			return false;
		}
		factory = new LWF.CombinedMeshRenderer.Factory(data, base.gameObject, zOffset, zRate, renderQueueOffset, camera, texturePrefix, fontPrefix, textureLoader, textureUnloader);
		lwf = new global::LWF.LWF(data, factory);
		if (cachingFrames == 0)
		{
			LWF.Format.Movie[] movies = data.movies;
			foreach (LWF.Format.Movie movie in movies)
			{
				if (cachingFrames < movie.frames)
				{
					cachingFrames = movie.frames;
				}
			}
			if (cachingFrames == 0)
			{
				cachingFrames = 1;
			}
		}
		meshes = ResourceCache.SharedInstance().AddRenderedMesh(lwfName, cachingFrames);
		frameNo = 0;
		return true;
	}

	protected bool InitializeAllMeshes()
	{
		for (int i = 0; i < meshes.Length; i++)
		{
			if (lwf != null)
			{
				Mesh mesh = meshes[i];
				if (mesh == null)
				{
					Mesh mesh2 = factory.mesh;
					mesh = new Mesh();
					meshes[i] = mesh;
					factory.mesh = mesh;
					factory.buffer.objects = null;
					lwf.ForceExec();
					lwf.Render();
					factory.mesh = mesh2;
				}
				factory.meshFilter.sharedMesh = mesh;
			}
		}
		return true;
	}

	protected virtual void Update()
	{
		if (!initialized || !isPlaying)
		{
			return;
		}
		changeFrameTimer -= Time.deltaTime;
		if (!(changeFrameTimer <= 0f))
		{
			return;
		}
		changeFrameTimer = changeFrameTime;
		bool flag = endFrame < startFrame;
		if (isLooping)
		{
			if (flag)
			{
				frameNo--;
				if (frameNo < endFrame)
				{
					frameNo = startFrame;
				}
			}
			else
			{
				frameNo++;
				if (frameNo > endFrame)
				{
					frameNo = startFrame;
				}
			}
			UpdateLWF();
		}
		else
		{
			if (!isPlayOnce)
			{
				return;
			}
			if (flag)
			{
				frameNo--;
				if (frameNo <= endFrame)
				{
					frameNo = endFrame;
					if (!completionDelegateCalled && animationCompleteDelegate != null)
					{
						completionDelegateCalled = true;
						animationCompleteDelegate(startFrame, endFrame);
					}
				}
				else
				{
					UpdateLWF();
				}
				return;
			}
			frameNo++;
			if (frameNo >= endFrame)
			{
				frameNo = endFrame;
				if (!completionDelegateCalled && animationCompleteDelegate != null)
				{
					completionDelegateCalled = true;
					animationCompleteDelegate(startFrame, endFrame);
				}
			}
			else
			{
				UpdateLWF();
			}
		}
	}

	protected virtual int UpdateLWF()
	{
		if (lwf != null)
		{
			Mesh mesh = null;
			try
			{
				mesh = meshes[frameNo];
			}
			catch
			{
				Debug.LogError(base.gameObject.name + " is trying to use non-existent LWF frames, frame no: " + frameNo);
			}
			if (mesh == null)
			{
				try
				{
					Mesh mesh2 = factory.mesh;
					mesh = new Mesh();
					meshes[frameNo] = mesh;
					factory.mesh = mesh;
					factory.buffer.objects = null;
					lwf.ForceExec();
					lwf.Render();
					factory.mesh = mesh2;
				}
				catch
				{
				}
			}
			factory.meshFilter.sharedMesh = mesh;
			currentFrame = frameNo;
		}
		return frameNo;
	}

	public void PlayLoopedClip(int startFrame, int clipLength)
	{
		PlayLoopedClip(startFrame, clipLength, changeFrameNow: true);
	}

	public void PlayLoopedClip(int startFrame, int clipLength, bool changeFrameNow)
	{
		this.startFrame = startFrame;
		endFrame = startFrame + clipLength;
		isLooping = true;
		isPlayOnce = false;
		if (changeFrameNow)
		{
			frameNo = startFrame;
			changeFrameTimer = changeFrameTime;
			UpdateLWF();
		}
		else
		{
			frameNo = startFrame - 1;
		}
		if (!isPlaying)
		{
			isPlaying = true;
		}
	}

	public void PlayClipOnce(int startFrame, int clipLength)
	{
		PlayClipOnce(startFrame, clipLength, changeFrameNow: true);
	}

	public void PlayClipOnce(int startFrame, int clipLength, bool changeFrameNow)
	{
		this.startFrame = startFrame;
		endFrame = startFrame + clipLength;
		isLooping = false;
		isPlayOnce = true;
		completionDelegateCalled = false;
		if (changeFrameNow)
		{
			frameNo = startFrame;
			changeFrameTimer = changeFrameTime;
			UpdateLWF();
		}
		else
		{
			frameNo = startFrame - 1;
		}
		if (!isPlaying)
		{
			isPlaying = true;
		}
	}

	public void SetTickRate(float tick)
	{
		SetTickRate(tick, resetTimer: false);
	}

	public void SetTickRate(float tick, bool resetTimer)
	{
		changeFrameTime = tick;
		if (resetTimer)
		{
			changeFrameTimer = changeFrameTime;
		}
	}

	public void SetTickRateToDefault()
	{
		changeFrameTime = GetDefaultTick();
	}

	public float GetDefaultTick()
	{
		return lwf.tick;
	}

	public virtual void Play()
	{
		isPlaying = true;
	}

	public virtual void Stop()
	{
		isPlaying = false;
	}

	public bool IsInitialized()
	{
		return initialized;
	}

	public void SetFrameNo(int frameNo)
	{
		if (IsInitialized())
		{
			this.frameNo = frameNo;
			UpdateLWF();
		}
		else
		{
			StartCoroutine("SetFrameAfterInitialized", frameNo);
		}
	}

	protected IEnumerator SetFrameAfterInitialized(int frameNo)
	{
		while (!IsInitialized())
		{
			yield return new WaitForSeconds(0.2f);
		}
		this.frameNo = frameNo;
		UpdateLWF();
	}

	public virtual void OnDestroy()
	{
		if (lwfName != null)
		{
			if (lwf != null)
			{
				lwf.Destroy();
				lwf = null;
			}
			if (factory != null)
			{
				factory.Destruct();
				factory = null;
			}
			if (meshes != null)
			{
				meshes = null;
				ResourceCache.SharedInstance().DeleteRenderedMesh(lwfName);
			}
			ResourceCache.SharedInstance().UnloadLWFData(lwfName);
		}
	}
}
