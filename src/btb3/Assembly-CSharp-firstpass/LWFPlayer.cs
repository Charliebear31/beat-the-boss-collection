using System;
using System.Collections;
using System.Collections.Generic;
using LWF;
using LWF.CombinedMeshRenderer;
using LWF.Format;
using LWF.UnityRenderer;
using UnityEngine;

public class LWFPlayer : MonoBehaviour
{
	public global::LWF.LWF lwf;

	public LWF.CombinedMeshRenderer.Factory factory;

	public string lwfName;

	public Mesh[] meshes;

	public int frameNo;

	public bool isAlive;

	protected WaitForSeconds waitForSeconds;

	protected List<Action<LWFPlayer>> lwfLoadCallbacks;

	protected List<Action<LWFPlayer>> lwfDestroyCallbacks;

	protected int activateCount = 1;

	protected int resumeCount;

	public LWFPlayer()
	{
		isAlive = true;
		lwfLoadCallbacks = new List<Action<LWFPlayer>>();
		lwfDestroyCallbacks = new List<Action<LWFPlayer>>();
	}

	public virtual void OnDestroy()
	{
		isAlive = false;
		if (lwfName != null)
		{
			lwfDestroyCallbacks.ForEach(delegate(Action<LWFPlayer> c)
			{
				c(this);
			});
			lwfDestroyCallbacks = null;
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

	public virtual bool Load(string path, string texturePrefix = "", string fontPrefix = "", float zOffset = 0f, float zRate = 1f, int renderQueueOffset = 0, int cachingFrames = 0, Camera camera = null, bool autoPlay = true, Func<Data, bool> lwfDataCallback = null, Action<LWFPlayer> lwfLoadCallback = null, Action<LWFPlayer> lwfDestroyCallback = null, Func<string, byte[]> lwfDataLoader = null, Func<string, Texture2D> textureLoader = null, Action<Texture2D> textureUnloader = null)
	{
		lwfName = path;
		if (camera == null)
		{
			camera = Camera.main;
		}
		if (lwfLoadCallback != null)
		{
			lwfLoadCallbacks.Add(lwfLoadCallback);
		}
		if (lwfDestroyCallback != null)
		{
			lwfDestroyCallbacks.Add(lwfDestroyCallback);
		}
		Data data = ResourceCache.SharedInstance().LoadLWFData(lwfName, lwfDataLoader);
		if (data == null || !data.Check())
		{
			return false;
		}
		if (lwfDataCallback != null && !lwfDataCallback(data))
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
		OnLoad();
		if (autoPlay)
		{
			Play();
		}
		return true;
	}

	public void AddLoadCallback(Action<LWFPlayer> lwfLoadCallback)
	{
		if (lwf != null)
		{
			lwfLoadCallback(this);
		}
		else
		{
			lwfLoadCallbacks.Add(lwfLoadCallback);
		}
	}

	public void AddDestroyCallback(Action<LWFPlayer> lwfDestroyCallback)
	{
		lwfDestroyCallbacks.Add(lwfDestroyCallback);
	}

	public virtual void OnLoad()
	{
		lwfLoadCallbacks.ForEach(delegate(Action<LWFPlayer> c)
		{
			c(this);
		});
		lwfLoadCallbacks = null;
	}

	public virtual void FitForHeight(int stageHeight)
	{
		AddLoadCallback(delegate
		{
			lwf.FitForHeight(stageHeight);
		});
	}

	public virtual void FitForWidth(int stageWidth)
	{
		AddLoadCallback(delegate
		{
			lwf.FitForWidth(stageWidth);
		});
	}

	public virtual void ScaleForHeight(int stageHeight)
	{
		AddLoadCallback(delegate
		{
			lwf.ScaleForHeight(stageHeight);
		});
	}

	public virtual void ScaleForWidth(int stageWidth)
	{
		AddLoadCallback(delegate
		{
			lwf.ScaleForWidth(stageWidth);
		});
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

	public virtual void Play()
	{
		resumeCount++;
		if (resumeCount == 1)
		{
			waitForSeconds = new WaitForSeconds(lwf.tick);
			StartCoroutine("UpdateLWF");
		}
	}

	public virtual void Stop()
	{
		resumeCount--;
		if (resumeCount == 0)
		{
			StopCoroutine("UpdateLWF");
		}
	}

	public virtual void Activate()
	{
		activateCount++;
		if (activateCount == 1)
		{
			base.gameObject.SetActive(value: true);
		}
	}

	public virtual void Deactivate()
	{
		activateCount--;
		if (activateCount == 0)
		{
			base.gameObject.SetActive(value: false);
		}
	}

	protected virtual IEnumerator UpdateLWF()
	{
		while (true)
		{
			if (lwf != null)
			{
				Mesh mesh = meshes[frameNo];
				if (mesh == null)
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
				factory.meshFilter.sharedMesh = mesh;
				if (++frameNo >= meshes.Length)
				{
					frameNo = 0;
				}
			}
			yield return waitForSeconds;
		}
	}
}
