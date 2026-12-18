using System;
using System.Collections.Generic;

namespace LWF;

public class LWF
{
	public enum TweenMode
	{
		Movie,
		LWF
	}

	private static int m_instanceOffset;

	private static int m_iObjectOffset;

	private static float ROUND_OFF_TICK_RATE = 0.05f;

	private Data m_data;

	private IRendererFactory m_rendererFactory;

	private int m_rootMovieStringId;

	private Property m_property;

	private Movie m_rootMovie;

	private IObject[] m_instances;

	private Button m_focus;

	private Button m_pressed;

	private Button m_buttonHead;

	private Dictionary<List<string>, Action<Movie>> m_movieCommands;

	private Func<ProgramObject, int, int, int, Renderer>[] m_programObjectConstructors;

	private Action<LWF> m_detachHandler;

	private Dictionary<int, bool> m_allowButtonList;

	private Dictionary<int, bool> m_denyButtonList;

	private List<Action<LWF>> m_execHandlers;

	private Dictionary<string, TextDictionaryItem> m_textDictionary;

	private int m_frameRate;

	private int m_execLimit;

	private int m_renderingIndex;

	private int m_renderingIndexOffsetted;

	private int m_renderingCount;

	private int m_depth;

	private int m_execCount;

	private int m_updateCount;

	private int m_instanceId;

	private double m_time;

	private float m_progress;

	private float m_tick;

	private float m_roundOffTick;

	private float m_thisTick;

	private Movie m_parent;

	private string m_attachName;

	private bool m_attachVisible;

	private bool m_execDisabled;

	private bool m_executedForExecDisabled;

	private bool m_interceptByNotAllowOrDenyButtons;

	private bool m_intercepted;

	private bool m_propertyDirty;

	private float m_pointX;

	private float m_pointY;

	private bool m_pressing;

	private Matrix m_matrix;

	private Matrix m_matrixIdentity;

	private ColorTransform m_colorTransform;

	private ColorTransform m_colorTransformIdentity;

	private bool m_alive;

	private int m_eventOffset;

	private List<Action<Movie, Button>>[] m_eventHandlers;

	private Dictionary<string, List<Action<Movie, Button>>> m_genericEventHandlerDictionary;

	private MovieEventHandlers[] m_movieEventHandlers;

	private ButtonEventHandlers[] m_buttonEventHandlers;

	private Dictionary<string, MovieEventHandlers> m_movieEventHandlersByFullName;

	private Dictionary<string, ButtonEventHandlers> m_buttonEventHandlersByFullName;

	public Data data => m_data;

	public bool interactive { get; set; }

	public float scaleByStage { get; set; }

	public bool isExecDisabled => m_execDisabled;

	public bool attachVisible => m_attachVisible;

	public bool isPropertyDirty => m_propertyDirty;

	public bool isLWFAttached { get; set; }

	public object privateData { get; set; }

	public TweenMode tweenMode { get; set; }

	public object tweens { get; set; }

	public IRendererFactory rendererFactory => m_rendererFactory;

	public Property property => m_property;

	public Movie rootMovie => m_rootMovie;

	public Button focus => m_focus;

	public Button pressed => m_pressed;

	public Button buttonHead
	{
		get
		{
			return m_buttonHead;
		}
		set
		{
			m_buttonHead = value;
		}
	}

	public float pointX => m_pointX;

	public float pointY => m_pointY;

	public bool pressing => m_pressing;

	public int frameRate => m_frameRate;

	public int renderingIndex => m_renderingIndex;

	public int renderingIndexOffsetted => m_renderingIndexOffsetted;

	public int renderingCount => m_renderingCount;

	public int execCount => m_execCount;

	public int updateCount => m_updateCount;

	public int instanceId => m_instanceId;

	public float width => m_data.header.width;

	public float height => m_data.header.height;

	public double time => m_time;

	public float tick => m_tick;

	public float thisTick => m_thisTick;

	public bool alive => m_alive;

	public Movie parent
	{
		get
		{
			return m_parent;
		}
		set
		{
			m_parent = value;
		}
	}

	public string name => m_data.strings[m_data.header.nameStringId];

	public string attachName
	{
		get
		{
			return m_attachName;
		}
		set
		{
			m_attachName = value;
		}
	}

	public int depth
	{
		get
		{
			return m_depth;
		}
		set
		{
			m_depth = value;
		}
	}

	public Action<LWF> detachHandler
	{
		get
		{
			return m_detachHandler;
		}
		set
		{
			m_detachHandler = value;
		}
	}

	public bool interceptByNotAllowOrDenyButtons
	{
		get
		{
			return m_interceptByNotAllowOrDenyButtons;
		}
		set
		{
			m_interceptByNotAllowOrDenyButtons = value;
		}
	}

	public bool intercepted => interactive && m_intercepted;

	public Movie this[string instanceName] => SearchMovieInstance(instanceName);

	public LWF(Data lwfData, IRendererFactory r)
	{
		m_data = lwfData;
		interactive = m_data.buttonConditions.Length > 0;
		m_frameRate = m_data.header.frameRate;
		m_execLimit = 3;
		m_tick = 1f / (float)m_frameRate;
		m_roundOffTick = m_tick * ROUND_OFF_TICK_RATE;
		m_attachVisible = true;
		m_interceptByNotAllowOrDenyButtons = true;
		m_intercepted = false;
		scaleByStage = 1f;
		m_pointX = float.MinValue;
		m_pointY = float.MinValue;
		m_pressing = false;
		m_instanceId = ++m_instanceOffset;
		m_alive = true;
		if (!interactive && m_data.frames.Length == 1)
		{
			DisableExec();
		}
		m_property = new Property(this);
		m_instances = new IObject[m_data.instanceNames.Length];
		InitEvent();
		m_movieCommands = new Dictionary<List<string>, Action<Movie>>();
		m_programObjectConstructors = new Func<ProgramObject, int, int, int, Renderer>[m_data.programObjects.Length];
		m_textDictionary = new Dictionary<string, TextDictionaryItem>();
		m_matrix = new Matrix();
		m_matrixIdentity = new Matrix();
		m_colorTransform = new ColorTransform();
		m_colorTransformIdentity = new ColorTransform();
		Init();
		SetRendererFactory(r);
	}

	public void PlayAnimation(int animationId, Movie movie, Button button = null)
	{
		int num = 0;
		int[] array = m_data.animations[animationId];
		Movie movie2 = movie;
		while (true)
		{
			switch ((Animation)array[num++])
			{
			case Animation.END:
				return;
			case Animation.PLAY:
				movie2.Play();
				break;
			case Animation.STOP:
				movie2.Stop();
				break;
			case Animation.NEXTFRAME:
				movie2.NextFrame();
				break;
			case Animation.PREVFRAME:
				movie2.PrevFrame();
				break;
			case Animation.GOTOFRAME:
				movie2.GotoFrameInternal(array[num++]);
				break;
			case Animation.GOTOLABEL:
				movie2.GotoFrame(SearchFrame(movie2, array[num++]));
				break;
			case Animation.SETTARGET:
			{
				movie2 = movie;
				int num3 = array[num++];
				if (num3 == 0)
				{
					break;
				}
				for (int i = 0; i < num3; i++)
				{
					int num4 = array[num++];
					switch ((Animation)num4)
					{
					case Animation.INSTANCE_TARGET_ROOT:
						movie2 = m_rootMovie;
						break;
					case Animation.INSTANCE_TARGET_PARENT:
						movie2 = movie2.parent;
						if (movie2 == null)
						{
							movie2 = m_rootMovie;
						}
						break;
					default:
						movie2 = movie2.SearchMovieInstanceByInstanceId(num4, recursive: false);
						if (movie2 == null)
						{
							movie2 = movie;
						}
						break;
					}
				}
				break;
			}
			case Animation.EVENT:
			{
				int num2 = array[num++];
				if (m_eventHandlers[num2] != null)
				{
					m_eventHandlers[num2].ForEach(delegate(Action<Movie, Button> h)
					{
						h(movie, button);
					});
				}
				break;
			}
			case Animation.CALL:
				num++;
				break;
			}
		}
	}

	public void SetRendererFactory(IRendererFactory rendererFactory = null)
	{
		if (rendererFactory == null)
		{
			rendererFactory = new NullRendererFactory();
		}
		m_rendererFactory = rendererFactory;
		m_rendererFactory.Init(this);
	}

	public void SetFrameRate(int f)
	{
		if (f != 0)
		{
			m_frameRate = f;
			m_tick = 1f / (float)m_frameRate;
		}
	}

	public void SetPreferredFrameRate(int f, int execLimit = 2)
	{
		if (f != 0)
		{
			m_execLimit = (int)Math.Ceiling((double)m_frameRate / (double)f) + execLimit;
		}
	}

	public void FitForHeight(int stageHeight)
	{
		Utility.FitForHeight(this, stageHeight);
	}

	public void FitForWidth(int stageWidth)
	{
		Utility.FitForWidth(this, stageWidth);
	}

	public void ScaleForHeight(int stageHeight)
	{
		Utility.ScaleForHeight(this, stageHeight);
	}

	public void ScaleForWidth(int stageWidth)
	{
		Utility.ScaleForWidth(this, stageWidth);
	}

	public void RenderOffset()
	{
		m_renderingIndexOffsetted = 0;
	}

	public void ClearRenderOffset()
	{
		m_renderingIndexOffsetted = m_renderingIndex;
	}

	public int RenderObject(int count = 1)
	{
		m_renderingIndex += count;
		m_renderingIndexOffsetted += count;
		return m_renderingIndex;
	}

	public void SetAttachVisible(bool visible)
	{
		m_attachVisible = visible;
	}

	public void ClearFocus(Button button)
	{
		if (m_focus == button)
		{
			m_focus = null;
		}
	}

	public void ClearPressed(Button button)
	{
		if (m_pressed == button)
		{
			m_pressed = null;
		}
	}

	public void ClearIntercepted()
	{
		m_intercepted = false;
	}

	public void Init()
	{
		m_time = 0.0;
		m_progress = 0f;
		Array.Clear(m_instances, 0, m_instances.Length);
		m_focus = null;
		m_movieCommands.Clear();
		m_rootMovieStringId = GetStringId("_root");
		if (m_rootMovie != null)
		{
			m_rootMovie.Destroy();
		}
		m_rootMovie = new Movie(this, null, m_data.header.rootMovieId, SearchInstanceId(m_rootMovieStringId));
	}

	private Matrix CalcMatrix(Matrix matrix)
	{
		Property property = m_property;
		if (property.hasMatrix)
		{
			if (matrix != null)
			{
				return Utility.CalcMatrix(m_matrix, matrix, property.matrix);
			}
			return property.matrix;
		}
		return (matrix != null) ? matrix : m_matrixIdentity;
	}

	private ColorTransform CalcColorTransform(ColorTransform colorTransform)
	{
		Property property = m_property;
		if (property.hasColorTransform)
		{
			if (colorTransform != null)
			{
				return Utility.CalcColorTransform(m_colorTransform, colorTransform, property.colorTransform);
			}
			return property.colorTransform;
		}
		return (colorTransform != null) ? colorTransform : m_colorTransformIdentity;
	}

	public int Exec(float tick = 0f, Matrix matrix = null, ColorTransform colorTransform = null)
	{
		bool flag = false;
		float progress = m_progress;
		m_thisTick = tick;
		if (m_execDisabled && tweens == null)
		{
			if (!m_executedForExecDisabled)
			{
				m_execCount++;
				m_rootMovie.Exec();
				m_rootMovie.PostExec(progressing: true);
				m_executedForExecDisabled = true;
				flag = true;
			}
		}
		else
		{
			bool progressing = true;
			if (tick == 0f)
			{
				m_progress = m_tick;
			}
			else if (tick < 0f)
			{
				m_progress = m_tick;
				progressing = false;
			}
			else if (m_time == 0.0)
			{
				m_time += m_tick;
				m_progress += m_tick;
			}
			else
			{
				m_time += tick;
				m_progress += tick;
			}
			if (m_execHandlers != null)
			{
				m_execHandlers.ForEach(delegate(Action<LWF> h)
				{
					h(this);
				});
			}
			int num = m_execLimit;
			while (m_progress >= m_tick - m_roundOffTick)
			{
				if (--num < 0)
				{
					m_progress = 0f;
					break;
				}
				m_progress -= m_tick;
				m_execCount++;
				m_rootMovie.Exec();
				m_rootMovie.PostExec(progressing);
				flag = true;
			}
			if (m_progress < m_roundOffTick)
			{
				m_progress = 0f;
			}
			m_buttonHead = null;
			if (interactive && m_rootMovie.hasButton)
			{
				m_rootMovie.LinkButton();
			}
		}
		if (flag || isLWFAttached || isPropertyDirty || matrix != null || colorTransform != null)
		{
			Update(matrix, colorTransform);
		}
		if (!m_execDisabled && tick < 0f)
		{
			m_progress = progress;
		}
		return m_renderingCount;
	}

	public int ForceExec(Matrix matrix = null, ColorTransform colorTransform = null)
	{
		return Exec(0f, matrix, colorTransform);
	}

	public int ForceExecWithoutProgress(Matrix matrix = null, ColorTransform colorTransform = null)
	{
		return Exec(-1f, matrix, colorTransform);
	}

	public void Update(Matrix matrix = null, ColorTransform colorTransform = null)
	{
		m_updateCount++;
		Matrix m = CalcMatrix(matrix);
		ColorTransform c = CalcColorTransform(colorTransform);
		m_renderingIndex = 0;
		m_renderingIndexOffsetted = 0;
		m_rootMovie.Update(m, c);
		m_renderingCount = m_renderingIndex;
		m_propertyDirty = false;
	}

	public int Render(int rIndex = 0, int rCount = 0, int rOffset = int.MinValue)
	{
		int num = m_renderingCount;
		if (rCount > 0)
		{
			m_renderingCount = rCount;
		}
		m_renderingIndex = rIndex;
		m_renderingIndexOffsetted = rIndex;
		if (m_property.hasRenderingOffset)
		{
			RenderOffset();
			rOffset = m_property.renderingOffset;
		}
		m_rendererFactory.BeginRender(this);
		m_rootMovie.Render(m_attachVisible, rOffset);
		m_rendererFactory.EndRender(this);
		m_renderingCount = num;
		return m_renderingCount;
	}

	public int Inspect(Action<Object, int, int, int> inspector, int hierarchy = 0, int inspectDepth = 0, int rIndex = 0, int rCount = 0, int rOffset = int.MinValue)
	{
		int num = m_renderingCount;
		if (rCount > 0)
		{
			m_renderingCount = rCount;
		}
		m_renderingIndex = rIndex;
		m_renderingIndexOffsetted = rIndex;
		if (m_property.hasRenderingOffset)
		{
			RenderOffset();
			rOffset = m_property.renderingOffset;
		}
		m_rootMovie.Inspect(inspector, hierarchy, inspectDepth, rOffset);
		m_renderingCount = num;
		return m_renderingCount;
	}

	public void Destroy()
	{
		m_rootMovie.Destroy();
		m_alive = false;
	}

	public int GetIObjectOffset()
	{
		return ++m_iObjectOffset;
	}

	public Movie SearchMovieInstance(int stringId)
	{
		return SearchMovieInstanceByInstanceId(SearchInstanceId(stringId));
	}

	public Movie SearchMovieInstance(string instanceName)
	{
		if (instanceName.Contains("."))
		{
			string[] array = instanceName.Split('.');
			if (array[0] != m_data.strings[m_rootMovieStringId])
			{
				return null;
			}
			Movie movie = m_rootMovie;
			for (int i = 1; i < array.Length; i++)
			{
				movie = movie.SearchMovieInstance(array[i], recursive: false);
				if (movie == null)
				{
					return null;
				}
			}
			return movie;
		}
		return SearchMovieInstance(GetStringId(instanceName));
	}

	public Movie SearchMovieInstanceByInstanceId(int instId)
	{
		if (instId < 0 || instId >= m_instances.Length)
		{
			return null;
		}
		for (IObject @object = m_instances[instId]; @object != null; @object = @object.nextInstance)
		{
			if (@object.IsMovie())
			{
				return (Movie)@object;
			}
		}
		return null;
	}

	public Button SearchButtonInstance(int stringId)
	{
		return SearchButtonInstanceByInstanceId(SearchInstanceId(stringId));
	}

	public Button SearchButtonInstance(string instanceName)
	{
		if (instanceName.Contains("."))
		{
			string[] array = instanceName.Split('.');
			if (array[0] != m_data.strings[m_rootMovieStringId])
			{
				return null;
			}
			Movie movie = m_rootMovie;
			for (int i = 1; i < array.Length; i++)
			{
				if (i == array.Length - 1)
				{
					return movie.SearchButtonInstance(array[i], recursive: false);
				}
				movie = movie.SearchMovieInstance(array[i], recursive: false);
				if (movie == null)
				{
					return null;
				}
			}
			return null;
		}
		return SearchButtonInstance(GetStringId(instanceName));
	}

	public Button SearchButtonInstanceByInstanceId(int instId)
	{
		if (instId < 0 || instId >= m_instances.Length)
		{
			return null;
		}
		for (IObject @object = m_instances[instId]; @object != null; @object = @object.nextInstance)
		{
			if (@object.IsButton())
			{
				return (Button)@object;
			}
		}
		return null;
	}

	public IObject GetInstance(int instId)
	{
		return m_instances[instId];
	}

	public void SetInstance(int instId, IObject instance)
	{
		m_instances[instId] = instance;
	}

	public Func<ProgramObject, int, int, int, Renderer> GetProgramObjectConstructor(string programObjectName)
	{
		return GetProgramObjectConstructor(SearchProgramObjectId(programObjectName));
	}

	public Func<ProgramObject, int, int, int, Renderer> GetProgramObjectConstructor(int programObjectId)
	{
		if (programObjectId < 0 || programObjectId >= m_data.programObjects.Length)
		{
			return null;
		}
		return m_programObjectConstructors[programObjectId];
	}

	public void SetProgramObjectConstructor(string programObjectName, Func<ProgramObject, int, int, int, Renderer> programObjectConstructor)
	{
		SetProgramObjectConstructor(SearchProgramObjectId(programObjectName), programObjectConstructor);
	}

	public void SetProgramObjectConstructor(int programObjectId, Func<ProgramObject, int, int, int, Renderer> programObjectConstructor)
	{
		if (programObjectId >= 0 && programObjectId < m_data.programObjects.Length)
		{
			m_programObjectConstructors[programObjectId] = programObjectConstructor;
		}
	}

	public void ExecMovieCommand()
	{
		if (m_movieCommands.Count == 0)
		{
			return;
		}
		List<List<string>> list = new List<List<string>>();
		foreach (KeyValuePair<List<string>, Action<Movie>> movieCommand in m_movieCommands)
		{
			bool flag = true;
			Movie movie = m_rootMovie;
			foreach (string item in movieCommand.Key)
			{
				movie = movie.SearchMovieInstance(item);
				if (movie == null)
				{
					flag = false;
					break;
				}
			}
			if (flag)
			{
				movieCommand.Value(movie);
				list.Add(movieCommand.Key);
			}
		}
		foreach (List<string> item2 in list)
		{
			m_movieCommands.Remove(item2);
		}
	}

	public void SetMovieCommand(string[] instanceNames, Action<Movie> cmd)
	{
		List<string> list = new List<string>();
		foreach (string item in instanceNames)
		{
			list.Add(item);
		}
		m_movieCommands.Add(list, cmd);
		ExecMovieCommand();
	}

	public Movie SearchAttachedMovie(string attachName)
	{
		return m_rootMovie.SearchAttachedMovie(attachName);
	}

	public LWF SearchAttachedLWF(string attachName)
	{
		return m_rootMovie.SearchAttachedLWF(attachName);
	}

	public bool AddAllowButton(string buttonName)
	{
		int num = SearchInstanceId(GetStringId(buttonName));
		if (num < 0)
		{
			return false;
		}
		if (m_allowButtonList == null)
		{
			m_allowButtonList = new Dictionary<int, bool>();
		}
		m_allowButtonList[num] = true;
		return true;
	}

	public bool RemoveAllowButton(string buttonName)
	{
		if (m_allowButtonList == null)
		{
			return false;
		}
		int num = SearchInstanceId(GetStringId(buttonName));
		if (num < 0)
		{
			return false;
		}
		return m_allowButtonList.Remove(num);
	}

	public void ClearAllowButton()
	{
		m_allowButtonList = null;
	}

	public bool AddDenyButton(string buttonName)
	{
		int num = SearchInstanceId(GetStringId(buttonName));
		if (num < 0)
		{
			return false;
		}
		if (m_denyButtonList == null)
		{
			m_denyButtonList = new Dictionary<int, bool>();
		}
		m_denyButtonList[num] = true;
		return true;
	}

	public void DenyAllButtons()
	{
		if (m_denyButtonList == null)
		{
			m_denyButtonList = new Dictionary<int, bool>();
		}
		for (int i = 0; i < m_instances.Length; i++)
		{
			m_denyButtonList[i] = true;
		}
	}

	public bool RemoveDenyButton(string buttonName)
	{
		if (m_denyButtonList == null)
		{
			return false;
		}
		int num = SearchInstanceId(GetStringId(buttonName));
		if (num < 0)
		{
			return false;
		}
		return m_denyButtonList.Remove(num);
	}

	public void ClearDenyButton()
	{
		m_denyButtonList = null;
	}

	public void DisableExec()
	{
		m_execDisabled = true;
		m_executedForExecDisabled = false;
	}

	public void EnableExec()
	{
		m_execDisabled = false;
	}

	public void SetPropertyDirty()
	{
		m_propertyDirty = true;
		if (m_parent != null)
		{
			m_parent.lwf.SetPropertyDirty();
		}
	}

	public void AddExecHandler(Action<LWF> execHandler)
	{
		if (m_execHandlers == null)
		{
			m_execHandlers = new List<Action<LWF>>();
		}
		m_execHandlers.Add(execHandler);
	}

	public void RemoveExecHandler(Action<LWF> execHandler)
	{
		if (m_execHandlers != null)
		{
			m_execHandlers.RemoveAll((Action<LWF> h) => h == execHandler);
		}
	}

	public void ClearExecHandler()
	{
		m_execHandlers = null;
	}

	public void SetExecHandler(Action<LWF> execHandler)
	{
		ClearExecHandler();
		AddExecHandler(execHandler);
	}

	public void SetText(string textName, string text)
	{
		if (!m_textDictionary.TryGetValue(textName, out var value))
		{
			m_textDictionary[textName] = new TextDictionaryItem(text);
			return;
		}
		if (value.renderer != null)
		{
			value.renderer.SetText(text);
		}
		value.text = text;
	}

	public string GetText(string textName)
	{
		if (m_textDictionary.TryGetValue(textName, out var value))
		{
			return value.text;
		}
		return null;
	}

	public void SetTextRenderer(string fullPath, string textName, string text, TextRenderer textRenderer)
	{
		bool flag = false;
		string key = fullPath + "." + textName;
		if (m_textDictionary.TryGetValue(key, out var value))
		{
			value.renderer = textRenderer;
			if (!string.IsNullOrEmpty(value.text))
			{
				textRenderer.SetText(value.text);
				flag = true;
			}
		}
		else
		{
			m_textDictionary[key] = new TextDictionaryItem(text, textRenderer);
		}
		if (m_textDictionary.TryGetValue(textName, out value))
		{
			value.renderer = textRenderer;
			if (!flag && !string.IsNullOrEmpty(value.text))
			{
				textRenderer.SetText(value.text);
				flag = true;
			}
		}
		else
		{
			m_textDictionary[textName] = new TextDictionaryItem(text, textRenderer);
		}
		if (!flag)
		{
			textRenderer.SetText(text);
		}
	}

	public void ClearTextRenderer(string textName)
	{
		if (!m_textDictionary.TryGetValue(textName, out var value))
		{
			value.renderer = null;
		}
	}

	public int GetInstanceNameStringId(int instId)
	{
		if (instId < 0 || instId >= m_data.instanceNames.Length)
		{
			return -1;
		}
		return m_data.instanceNames[instId].stringId;
	}

	public int GetStringId(string str)
	{
		if (m_data.stringMap.TryGetValue(str, out var value))
		{
			return value;
		}
		return -1;
	}

	public int SearchInstanceId(int stringId)
	{
		if (stringId < 0 || stringId >= m_data.strings.Length)
		{
			return -1;
		}
		if (m_data.instanceNameMap.TryGetValue(stringId, out var value))
		{
			return value;
		}
		return -1;
	}

	public int SearchFrame(Movie movie, string label)
	{
		return SearchFrame(movie, GetStringId(label));
	}

	public int SearchFrame(Movie movie, int stringId)
	{
		if (stringId < 0 || stringId >= m_data.strings.Length)
		{
			return -1;
		}
		Dictionary<int, int> dictionary = m_data.labelMap[movie.objectId];
		if (dictionary.TryGetValue(stringId, out var value))
		{
			return value + 1;
		}
		return -1;
	}

	public Dictionary<int, int> GetMovieLabels(Movie movie)
	{
		if (movie == null)
		{
			return null;
		}
		return m_data.labelMap[movie.objectId];
	}

	public int SearchMovieLinkage(int stringId)
	{
		if (stringId < 0 || stringId >= m_data.strings.Length)
		{
			return -1;
		}
		if (m_data.movieLinkageMap.TryGetValue(stringId, out var value))
		{
			return m_data.movieLinkages[value].movieId;
		}
		return -1;
	}

	public string GetMovieLinkageName(int movieId)
	{
		if (m_data.movieLinkageNameMap.TryGetValue(movieId, out var value))
		{
			return m_data.strings[value];
		}
		return null;
	}

	public int SearchEventId(string eventName)
	{
		return SearchEventId(GetStringId(eventName));
	}

	public int SearchEventId(int stringId)
	{
		if (stringId < 0 || stringId >= m_data.strings.Length)
		{
			return -1;
		}
		if (m_data.eventMap.TryGetValue(stringId, out var value))
		{
			return value;
		}
		return -1;
	}

	public int SearchProgramObjectId(string programObjectName)
	{
		return SearchProgramObjectId(GetStringId(programObjectName));
	}

	public int SearchProgramObjectId(int stringId)
	{
		if (stringId < 0 || stringId >= m_data.strings.Length)
		{
			return -1;
		}
		if (m_data.programObjectMap.TryGetValue(stringId, out var value))
		{
			return value;
		}
		return -1;
	}

	private void InitEvent()
	{
		m_eventHandlers = new List<Action<Movie, Button>>[m_data.events.Length];
		m_genericEventHandlerDictionary = new Dictionary<string, List<Action<Movie, Button>>>();
		m_movieEventHandlers = new MovieEventHandlers[m_instances.Length];
		m_buttonEventHandlers = new ButtonEventHandlers[m_instances.Length];
	}

	private int GetEventOffset()
	{
		return m_eventOffset;
	}

	public int AddEventHandler(string eventName, Action<Movie, Button> eventHandler)
	{
		int num = SearchEventId(eventName);
		int result;
		if (num >= 0 && num < m_data.events.Length)
		{
			result = AddEventHandler(num, eventHandler);
		}
		else
		{
			if (!m_genericEventHandlerDictionary.TryGetValue(eventName, out var value))
			{
				value = new List<Action<Movie, Button>>();
				m_genericEventHandlerDictionary[eventName] = value;
			}
			result = ++m_eventOffset;
			value.Add(eventHandler);
		}
		return result;
	}

	public int AddEventHandler(int eventId, Action<Movie, Button> eventHandler)
	{
		if (eventId < 0 || eventId >= m_data.events.Length)
		{
			return -1;
		}
		List<Action<Movie, Button>> list = m_eventHandlers[eventId];
		if (list == null)
		{
			list = new List<Action<Movie, Button>>();
			m_eventHandlers[eventId] = list;
		}
		list.Add(eventHandler);
		return ++m_eventOffset;
	}

	public void RemoveEventHandler(string eventName, Action<Movie, Button> eventHandler)
	{
		int num = SearchEventId(eventName);
		if (num >= 0 && num < m_data.events.Length)
		{
			RemoveEventHandler(num, eventHandler);
			return;
		}
		m_genericEventHandlerDictionary[eventName]?.RemoveAll((Action<Movie, Button> h) => h == eventHandler);
	}

	public void RemoveEventHandler(int eventId, Action<Movie, Button> eventHandler)
	{
		if (eventId >= 0 && eventId < m_data.events.Length)
		{
			m_eventHandlers[eventId]?.RemoveAll((Action<Movie, Button> h) => h == eventHandler);
		}
	}

	public void ClearEventHandler(string eventName)
	{
		int num = SearchEventId(eventName);
		if (num >= 0 && num < m_data.events.Length)
		{
			ClearEventHandler(num);
		}
		else
		{
			m_genericEventHandlerDictionary.Remove(eventName);
		}
	}

	public void ClearEventHandler(int eventId)
	{
		if (eventId >= 0 && eventId < m_data.events.Length)
		{
			m_eventHandlers[eventId] = null;
		}
	}

	public void SetEventHandler(string eventName, Action<Movie, Button> eventHandler)
	{
		SetEventHandler(SearchEventId(eventName), eventHandler);
	}

	public void SetEventHandler(int eventId, Action<Movie, Button> eventHandler)
	{
		ClearEventHandler(eventId);
		AddEventHandler(eventId, eventHandler);
	}

	public void DispatchEvent(string eventName, Movie m = null, Button b = null)
	{
		if (m == null)
		{
			m = m_rootMovie;
		}
		int num = SearchEventId(eventName);
		if (num >= 0 && num < m_data.events.Length)
		{
			List<Action<Movie, Button>> list = new List<Action<Movie, Button>>(m_eventHandlers[num]);
			list.ForEach(delegate(Action<Movie, Button> h)
			{
				h(m, b);
			});
			return;
		}
		List<Action<Movie, Button>> list2 = new List<Action<Movie, Button>>(m_genericEventHandlerDictionary[eventName]);
		foreach (Action<Movie, Button> item in list2)
		{
			item(m, b);
		}
	}

	public MovieEventHandlers GetMovieEventHandlers(Movie m)
	{
		if (m_movieEventHandlersByFullName != null)
		{
			string fullName = m.GetFullName();
			if (fullName != null && m_movieEventHandlersByFullName.TryGetValue(fullName, out var value))
			{
				return value;
			}
		}
		int num = m.instanceId;
		if (num < 0 || num >= m_instances.Length)
		{
			return null;
		}
		return m_movieEventHandlers[num];
	}

	public int AddMovieEventHandler(string instanceName, Action<Movie> load = null, Action<Movie> postLoad = null, Action<Movie> unload = null, Action<Movie> enterFrame = null, Action<Movie> update = null, Action<Movie> render = null)
	{
		int num = SearchInstanceId(GetStringId(instanceName));
		if (num >= 0)
		{
			AddMovieEventHandler(num, load, postLoad, unload, enterFrame, update, render);
			return -1;
		}
		if (!instanceName.Contains("."))
		{
			return -1;
		}
		if (m_movieEventHandlersByFullName == null)
		{
			m_movieEventHandlersByFullName = new Dictionary<string, MovieEventHandlers>();
		}
		if (!m_movieEventHandlersByFullName.TryGetValue(instanceName, out var value))
		{
			value = new MovieEventHandlers();
			m_movieEventHandlersByFullName[instanceName] = value;
		}
		value.Add(load, postLoad, unload, enterFrame, update, render);
		SearchMovieInstance(num)?.SetHandlers(value);
		return ++m_eventOffset;
	}

	public int AddMovieEventHandler(int instId, Action<Movie> load = null, Action<Movie> postLoad = null, Action<Movie> unload = null, Action<Movie> enterFrame = null, Action<Movie> update = null, Action<Movie> render = null)
	{
		if (instId < 0 || instId >= m_instances.Length)
		{
			return -1;
		}
		MovieEventHandlers movieEventHandlers = m_movieEventHandlers[instId];
		if (movieEventHandlers == null)
		{
			movieEventHandlers = new MovieEventHandlers();
			m_movieEventHandlers[instId] = movieEventHandlers;
		}
		movieEventHandlers.Add(load, postLoad, unload, enterFrame, update, render);
		SearchMovieInstanceByInstanceId(instId)?.SetHandlers(movieEventHandlers);
		return ++m_eventOffset;
	}

	public void RemoveMovieEventHandler(string instanceName, Action<Movie> load = null, Action<Movie> postLoad = null, Action<Movie> unload = null, Action<Movie> enterFrame = null, Action<Movie> update = null, Action<Movie> render = null)
	{
		int num = SearchInstanceId(GetStringId(instanceName));
		MovieEventHandlers value;
		if (num >= 0)
		{
			RemoveMovieEventHandler(num, load, postLoad, unload, enterFrame, update, render);
		}
		else if (m_movieEventHandlersByFullName != null && m_movieEventHandlersByFullName.TryGetValue(instanceName, out value))
		{
			value.Remove(load, postLoad, unload, enterFrame, update, render);
		}
	}

	public void RemoveMovieEventHandler(int instId, Action<Movie> load = null, Action<Movie> postLoad = null, Action<Movie> unload = null, Action<Movie> enterFrame = null, Action<Movie> update = null, Action<Movie> render = null)
	{
		if (instId >= 0 && instId < m_instances.Length)
		{
			m_movieEventHandlers[instId]?.Remove(load, postLoad, unload, enterFrame, update, render);
		}
	}

	public void ClearMovieEventHandler(string instanceName)
	{
		int num = SearchInstanceId(GetStringId(instanceName));
		MovieEventHandlers value;
		if (num >= 0)
		{
			ClearMovieEventHandler(num);
		}
		else if (m_movieEventHandlersByFullName != null && m_movieEventHandlersByFullName.TryGetValue(instanceName, out value))
		{
			value.Clear();
		}
	}

	public void ClearMovieEventHandler(int instId)
	{
		if (instId >= 0 && instId < m_instances.Length)
		{
			m_movieEventHandlers[instId]?.Clear();
		}
	}

	public void ClearMovieEventHandler(string instanceName, MovieEventHandlers.Type type)
	{
		int num = SearchInstanceId(GetStringId(instanceName));
		MovieEventHandlers value;
		if (num >= 0)
		{
			ClearMovieEventHandler(num, type);
		}
		else if (m_movieEventHandlersByFullName != null && m_movieEventHandlersByFullName.TryGetValue(instanceName, out value))
		{
			value.Clear(type);
		}
	}

	public void ClearMovieEventHandler(int instId, MovieEventHandlers.Type type)
	{
		if (instId >= 0 && instId < m_instances.Length)
		{
			m_movieEventHandlers[instId]?.Clear(type);
		}
	}

	public void SetMovieEventHandler(string instanceName, Action<Movie> load = null, Action<Movie> postLoad = null, Action<Movie> unload = null, Action<Movie> enterFrame = null, Action<Movie> update = null, Action<Movie> render = null)
	{
		ClearMovieEventHandler(instanceName);
		AddMovieEventHandler(instanceName, load, postLoad, unload, enterFrame, update, render);
	}

	public void SetMovieEventHandler(int instId, Action<Movie> load = null, Action<Movie> postLoad = null, Action<Movie> unload = null, Action<Movie> enterFrame = null, Action<Movie> update = null, Action<Movie> render = null)
	{
		ClearMovieEventHandler(instId);
		AddMovieEventHandler(instId, load, postLoad, unload, enterFrame, update, render);
	}

	public ButtonEventHandlers GetButtonEventHandlers(Button b)
	{
		if (m_buttonEventHandlersByFullName != null)
		{
			string fullName = b.GetFullName();
			if (fullName != null && m_buttonEventHandlersByFullName.TryGetValue(fullName, out var value))
			{
				return value;
			}
		}
		int num = b.instanceId;
		if (num < 0 || num >= m_instances.Length)
		{
			return null;
		}
		return m_buttonEventHandlers[num];
	}

	public int AddButtonEventHandler(string instanceName, Action<Button> load = null, Action<Button> unload = null, Action<Button> enterFrame = null, Action<Button> update = null, Action<Button> render = null, Action<Button> press = null, Action<Button> release = null, Action<Button> rollOver = null, Action<Button> rollOut = null, Action<Button, int> keyPress = null)
	{
		interactive = true;
		int num = SearchInstanceId(GetStringId(instanceName));
		if (num >= 0)
		{
			return AddButtonEventHandler(num, load, unload, enterFrame, update, render, press, release, rollOver, rollOut, keyPress);
		}
		if (!instanceName.Contains("."))
		{
			return -1;
		}
		if (m_buttonEventHandlersByFullName == null)
		{
			m_buttonEventHandlersByFullName = new Dictionary<string, ButtonEventHandlers>();
		}
		if (!m_buttonEventHandlersByFullName.TryGetValue(instanceName, out var value))
		{
			value = new ButtonEventHandlers();
			m_buttonEventHandlersByFullName[instanceName] = value;
		}
		value.Add(load, unload, enterFrame, update, render, press, release, rollOver, rollOut, keyPress);
		SearchButtonInstance(num)?.SetHandlers(value);
		return ++m_eventOffset;
	}

	public int AddButtonEventHandler(int instId, Action<Button> load = null, Action<Button> unload = null, Action<Button> enterFrame = null, Action<Button> update = null, Action<Button> render = null, Action<Button> press = null, Action<Button> release = null, Action<Button> rollOver = null, Action<Button> rollOut = null, Action<Button, int> keyPress = null)
	{
		interactive = true;
		if (instId < 0 || instId >= m_instances.Length)
		{
			return -1;
		}
		ButtonEventHandlers buttonEventHandlers = m_buttonEventHandlers[instId];
		if (buttonEventHandlers == null)
		{
			buttonEventHandlers = new ButtonEventHandlers();
			m_buttonEventHandlers[instId] = buttonEventHandlers;
		}
		buttonEventHandlers.Add(load, unload, enterFrame, update, render, press, release, rollOver, rollOut, keyPress);
		SearchButtonInstanceByInstanceId(instId)?.SetHandlers(buttonEventHandlers);
		return ++m_eventOffset;
	}

	public void RemoveButtonEventHandler(string instanceName, Action<Button> load = null, Action<Button> unload = null, Action<Button> enterFrame = null, Action<Button> update = null, Action<Button> render = null, Action<Button> press = null, Action<Button> release = null, Action<Button> rollOver = null, Action<Button> rollOut = null, Action<Button, int> keyPress = null)
	{
		int num = SearchInstanceId(GetStringId(instanceName));
		ButtonEventHandlers value;
		if (num >= 0)
		{
			RemoveButtonEventHandler(num, load, unload, enterFrame, update, render, press, release, rollOver, rollOut, keyPress);
		}
		else if (m_buttonEventHandlersByFullName != null && m_buttonEventHandlersByFullName.TryGetValue(instanceName, out value))
		{
			value.Remove(load, unload, enterFrame, update, render, press, release, rollOver, rollOut, keyPress);
		}
	}

	public void RemoveButtonEventHandler(int instId, Action<Button> load = null, Action<Button> unload = null, Action<Button> enterFrame = null, Action<Button> update = null, Action<Button> render = null, Action<Button> press = null, Action<Button> release = null, Action<Button> rollOver = null, Action<Button> rollOut = null, Action<Button, int> keyPress = null)
	{
		if (instId >= 0 && instId < m_instances.Length)
		{
			m_buttonEventHandlers[instId]?.Remove(load, unload, enterFrame, update, render, press, release, rollOver, rollOut, keyPress);
		}
	}

	public void ClearButtonEventHandler(string instanceName)
	{
		int num = SearchInstanceId(GetStringId(instanceName));
		ButtonEventHandlers value;
		if (num >= 0)
		{
			ClearButtonEventHandler(num);
		}
		else if (m_buttonEventHandlersByFullName != null && m_buttonEventHandlersByFullName.TryGetValue(instanceName, out value))
		{
			value.Clear();
		}
	}

	public void ClearButtonEventHandler(int instId)
	{
		if (instId >= 0 && instId < m_instances.Length)
		{
			m_buttonEventHandlers[instId]?.Clear();
		}
	}

	public void ClearButtonEventHandler(string instanceName, ButtonEventHandlers.Type type)
	{
		int num = SearchInstanceId(GetStringId(instanceName));
		ButtonEventHandlers value;
		if (num >= 0)
		{
			ClearButtonEventHandler(num, type);
		}
		else if (m_buttonEventHandlersByFullName != null && m_buttonEventHandlersByFullName.TryGetValue(instanceName, out value))
		{
			value.Clear(type);
		}
	}

	public void ClearButtonEventHandler(int instId, ButtonEventHandlers.Type type)
	{
		if (instId >= 0 && instId < m_instances.Length)
		{
			m_buttonEventHandlers[instId]?.Clear(type);
		}
	}

	public void SetButtonEventHandler(string instanceName, Action<Button> load = null, Action<Button> unload = null, Action<Button> enterFrame = null, Action<Button> update = null, Action<Button> render = null, Action<Button> press = null, Action<Button> release = null, Action<Button> rollOver = null, Action<Button> rollOut = null, Action<Button, int> keyPress = null)
	{
		ClearButtonEventHandler(instanceName);
		AddButtonEventHandler(instanceName, load, unload, enterFrame, update, render, press, release, rollOver, rollOut, keyPress);
	}

	public void SetButtonEventHandler(int instId, Action<Button> load = null, Action<Button> unload = null, Action<Button> enterFrame = null, Action<Button> update = null, Action<Button> render = null, Action<Button> press = null, Action<Button> release = null, Action<Button> rollOver = null, Action<Button> rollOut = null, Action<Button, int> keyPress = null)
	{
		ClearButtonEventHandler(instId);
		AddButtonEventHandler(instId, load, unload, enterFrame, update, render, press, release, rollOver, rollOut, keyPress);
	}

	public Button InputPoint(int px, int py)
	{
		m_intercepted = false;
		if (!interactive)
		{
			return null;
		}
		float px2 = px;
		float py2 = py;
		m_pointX = px2;
		m_pointY = py2;
		bool flag = false;
		for (Button buttonLink = m_buttonHead; buttonLink != null; buttonLink = buttonLink.buttonLink)
		{
			if (!buttonLink.CheckHit(px2, py2))
			{
				continue;
			}
			bool value2;
			if (m_allowButtonList != null)
			{
				if (!m_allowButtonList.TryGetValue(buttonLink.instanceId, out var _))
				{
					if (m_interceptByNotAllowOrDenyButtons)
					{
						m_intercepted = true;
						break;
					}
					continue;
				}
			}
			else if (m_denyButtonList != null && m_denyButtonList.TryGetValue(buttonLink.instanceId, out value2))
			{
				if (m_interceptByNotAllowOrDenyButtons)
				{
					m_intercepted = true;
					break;
				}
				continue;
			}
			flag = true;
			if (m_focus != buttonLink)
			{
				if (m_focus != null)
				{
					m_focus.RollOut();
				}
				m_focus = buttonLink;
				m_focus.RollOver();
			}
			break;
		}
		if (!flag && m_focus != null)
		{
			m_focus.RollOut();
			m_focus = null;
		}
		return m_focus;
	}

	public void InputPress()
	{
		if (interactive)
		{
			m_pressing = true;
			if (m_focus != null)
			{
				m_pressed = m_focus;
				m_focus.Press();
			}
		}
	}

	public void InputRelease()
	{
		if (interactive)
		{
			m_pressing = false;
			if (m_focus != null && m_pressed == m_focus)
			{
				m_focus.Release();
				m_pressed = null;
			}
		}
	}

	public void InputKeyPress(int code)
	{
		if (interactive)
		{
			for (Button buttonLink = m_buttonHead; buttonLink != null; buttonLink = buttonLink.buttonLink)
			{
				buttonLink.KeyPress(code);
			}
		}
	}
}
