using System;
using System.Collections.Generic;
using MiniJSON;
using UnityEngine;

public class BossModel : MonoBehaviour
{
	private BossCustomizationInfo[][] bossCustomizationInfoOrder = new BossCustomizationInfo[GHConst.CUSTOMIZE_BOSS_CATEGORY_COUNT][];

	private Dictionary<string, string[]> allBossText = new Dictionary<string, string[]>();

	public Dictionary<int, BossCustomizationProfile> allUserBossCustomizations = new Dictionary<int, BossCustomizationProfile>();

	public BossCustomizationProfile currentSelectedBoss;

	public Dictionary<BeardID, bool> beardBoughtStates = new Dictionary<BeardID, bool>();

	public Dictionary<BossBaseID, bool> bossBaseBoughtStates = new Dictionary<BossBaseID, bool>();

	public Dictionary<ClothingID, bool> clothingBoughtStates = new Dictionary<ClothingID, bool>();

	public Dictionary<ShoeID, bool> shoeBoughtStates = new Dictionary<ShoeID, bool>();

	public Dictionary<EyeID, bool> eyeBoughtStates = new Dictionary<EyeID, bool>();

	public Dictionary<GlassesID, bool> glassesBoughtStates = new Dictionary<GlassesID, bool>();

	public Dictionary<HairID, bool> hairBoughtStates = new Dictionary<HairID, bool>();

	public Dictionary<MouthID, bool> mouthBoughtStates = new Dictionary<MouthID, bool>();

	public Dictionary<NoseID, bool> noseBoughtStates = new Dictionary<NoseID, bool>();

	public Dictionary<HatID, bool> hatBoughtStates = new Dictionary<HatID, bool>();

	public Dictionary<BeardID, bool> beardNewStates = new Dictionary<BeardID, bool>();

	public Dictionary<BossBaseID, bool> bossBaseNewStates = new Dictionary<BossBaseID, bool>();

	public Dictionary<ClothingID, bool> clothingNewStates = new Dictionary<ClothingID, bool>();

	public Dictionary<ShoeID, bool> shoeNewStates = new Dictionary<ShoeID, bool>();

	public Dictionary<EyeID, bool> eyeNewStates = new Dictionary<EyeID, bool>();

	public Dictionary<GlassesID, bool> glassesNewStates = new Dictionary<GlassesID, bool>();

	public Dictionary<HairID, bool> hairNewStates = new Dictionary<HairID, bool>();

	public Dictionary<MouthID, bool> mouthNewStates = new Dictionary<MouthID, bool>();

	public Dictionary<NoseID, bool> noseNewStates = new Dictionary<NoseID, bool>();

	public Dictionary<HatID, bool> hatNewStates = new Dictionary<HatID, bool>();

	public Dictionary<BossVoiceID, BossCustomizationInfo> allBossVoiceInfo { get; private set; }

	public Dictionary<BossBaseID, BossCustomizationInfo> allBossBaseInfo { get; private set; }

	public Dictionary<ClothingID, BossCustomizationInfo> allClothingInfo { get; private set; }

	public Dictionary<ShoeID, BossCustomizationInfo> allShoeInfo { get; private set; }

	public Dictionary<BeardID, BossCustomizationInfo> allBeardInfo { get; private set; }

	public Dictionary<EyeID, BossCustomizationInfo> allEyeInfo { get; private set; }

	public Dictionary<HairID, BossCustomizationInfo> allHairInfo { get; private set; }

	public Dictionary<HatID, BossCustomizationInfo> allHatInfo { get; private set; }

	public Dictionary<MouthID, BossCustomizationInfo> allMouthInfo { get; private set; }

	public Dictionary<NoseID, BossCustomizationInfo> allNoseInfo { get; private set; }

	public Dictionary<GlassesID, BossCustomizationInfo> allGlassesInfo { get; private set; }

	public List<BossCustomizationInfo> allBossCustomizationInfo { get; private set; }

	public string GetJSONString()
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>();
		Dictionary<string, object> dictionary2 = new Dictionary<string, object>();
		foreach (int key in allUserBossCustomizations.Keys)
		{
			dictionary2[key + string.Empty] = allUserBossCustomizations[key].GetSaveDictionary();
		}
		Dictionary<string, object> dictionary3 = new Dictionary<string, object>();
		foreach (BeardID key2 in beardBoughtStates.Keys)
		{
			dictionary3[string.Concat(key2, string.Empty)] = beardBoughtStates[key2];
		}
		Dictionary<string, object> dictionary4 = new Dictionary<string, object>();
		foreach (BeardID key3 in beardNewStates.Keys)
		{
			dictionary4[string.Concat(key3, string.Empty)] = beardNewStates[key3];
		}
		Dictionary<string, object> dictionary5 = new Dictionary<string, object>();
		foreach (BossBaseID key4 in bossBaseBoughtStates.Keys)
		{
			dictionary5[string.Concat(key4, string.Empty)] = bossBaseBoughtStates[key4];
		}
		Dictionary<string, object> dictionary6 = new Dictionary<string, object>();
		foreach (BossBaseID key5 in bossBaseNewStates.Keys)
		{
			dictionary6[string.Concat(key5, string.Empty)] = bossBaseNewStates[key5];
		}
		Dictionary<string, object> dictionary7 = new Dictionary<string, object>();
		foreach (ClothingID key6 in clothingBoughtStates.Keys)
		{
			dictionary7[string.Concat(key6, string.Empty)] = clothingBoughtStates[key6];
		}
		Dictionary<string, object> dictionary8 = new Dictionary<string, object>();
		foreach (ClothingID key7 in clothingNewStates.Keys)
		{
			dictionary8[string.Concat(key7, string.Empty)] = clothingNewStates[key7];
		}
		Dictionary<string, object> dictionary9 = new Dictionary<string, object>();
		foreach (ShoeID key8 in shoeBoughtStates.Keys)
		{
			dictionary9[string.Concat(key8, string.Empty)] = shoeBoughtStates[key8];
		}
		Dictionary<string, object> dictionary10 = new Dictionary<string, object>();
		foreach (ShoeID key9 in shoeNewStates.Keys)
		{
			dictionary10[string.Concat(key9, string.Empty)] = shoeNewStates[key9];
		}
		Dictionary<string, object> dictionary11 = new Dictionary<string, object>();
		foreach (EyeID key10 in eyeBoughtStates.Keys)
		{
			dictionary11[string.Concat(key10, string.Empty)] = eyeBoughtStates[key10];
		}
		Dictionary<string, object> dictionary12 = new Dictionary<string, object>();
		foreach (EyeID key11 in eyeNewStates.Keys)
		{
			dictionary12[string.Concat(key11, string.Empty)] = eyeNewStates[key11];
		}
		Dictionary<string, object> dictionary13 = new Dictionary<string, object>();
		foreach (GlassesID key12 in glassesBoughtStates.Keys)
		{
			dictionary13[string.Concat(key12, string.Empty)] = glassesBoughtStates[key12];
		}
		Dictionary<string, object> dictionary14 = new Dictionary<string, object>();
		foreach (GlassesID key13 in glassesNewStates.Keys)
		{
			dictionary14[string.Concat(key13, string.Empty)] = glassesNewStates[key13];
		}
		Dictionary<string, object> dictionary15 = new Dictionary<string, object>();
		foreach (HairID key14 in hairBoughtStates.Keys)
		{
			dictionary15[string.Concat(key14, string.Empty)] = hairBoughtStates[key14];
		}
		Dictionary<string, object> dictionary16 = new Dictionary<string, object>();
		foreach (HairID key15 in hairNewStates.Keys)
		{
			dictionary16[string.Concat(key15, string.Empty)] = hairNewStates[key15];
		}
		Dictionary<string, object> dictionary17 = new Dictionary<string, object>();
		foreach (MouthID key16 in mouthBoughtStates.Keys)
		{
			dictionary17[string.Concat(key16, string.Empty)] = mouthBoughtStates[key16];
		}
		Dictionary<string, object> dictionary18 = new Dictionary<string, object>();
		foreach (MouthID key17 in mouthNewStates.Keys)
		{
			dictionary18[string.Concat(key17, string.Empty)] = mouthNewStates[key17];
		}
		Dictionary<string, object> dictionary19 = new Dictionary<string, object>();
		foreach (NoseID key18 in noseBoughtStates.Keys)
		{
			dictionary19[string.Concat(key18, string.Empty)] = noseBoughtStates[key18];
		}
		Dictionary<string, object> dictionary20 = new Dictionary<string, object>();
		foreach (NoseID key19 in noseNewStates.Keys)
		{
			dictionary20[string.Concat(key19, string.Empty)] = noseNewStates[key19];
		}
		Dictionary<string, object> dictionary21 = new Dictionary<string, object>();
		foreach (HatID key20 in hatBoughtStates.Keys)
		{
			dictionary21[string.Concat(key20, string.Empty)] = hatBoughtStates[key20];
		}
		Dictionary<string, object> dictionary22 = new Dictionary<string, object>();
		foreach (HatID key21 in hatNewStates.Keys)
		{
			dictionary22[string.Concat(key21, string.Empty)] = hatNewStates[key21];
		}
		dictionary["allUserBossCustomizationsDict"] = dictionary2;
		dictionary["beardBoughtStatesDict"] = dictionary3;
		dictionary["bossBaseBoughtStatesDict"] = dictionary5;
		dictionary["clothingBoughtStatesDict"] = dictionary7;
		dictionary["shoeBoughtStatesDict"] = dictionary9;
		dictionary["eyeBoughtStatesDict"] = dictionary11;
		dictionary["glassesBoughtStatesDict"] = dictionary13;
		dictionary["hairBoughtStatesDict"] = dictionary15;
		dictionary["mouthBoughtStatesDict"] = dictionary17;
		dictionary["noseBoughtStatesDict"] = dictionary19;
		dictionary["hatBoughtStatesDict"] = dictionary21;
		dictionary["beardNewStatesDict"] = dictionary4;
		dictionary["bossBaseNewStatesDict"] = dictionary6;
		dictionary["clothingNewStatesDict"] = dictionary8;
		dictionary["shoeNewStatesDict"] = dictionary10;
		dictionary["eyeNewStatesDict"] = dictionary12;
		dictionary["glassesNewStatesDict"] = dictionary14;
		dictionary["hairNewStatesDict"] = dictionary16;
		dictionary["mouthNewStatesDict"] = dictionary18;
		dictionary["noseNewStatesDict"] = dictionary20;
		dictionary["hatNewStatesDict"] = dictionary22;
		return Json.Serialize(dictionary);
	}

	public void Initialize(string iJSONString)
	{
		LoadAllBossText();
		if (iJSONString == null || iJSONString.Length < 1)
		{
			BossCustomizationProfile bossCustomizationProfile = new BossCustomizationProfile(iJoe: true);
			allUserBossCustomizations.Add(bossCustomizationProfile.bossIndex, bossCustomizationProfile);
			currentSelectedBoss = bossCustomizationProfile;
		}
		else
		{
			Dictionary<string, object> dictionary = Json.Deserialize(iJSONString) as Dictionary<string, object>;
			Dictionary<string, object> dictionary2 = dictionary["allUserBossCustomizationsDict"] as Dictionary<string, object>;
			foreach (string key21 in dictionary2.Keys)
			{
				BossCustomizationProfile bossCustomizationProfile2 = new BossCustomizationProfile(dictionary2[key21] as Dictionary<string, object>);
				allUserBossCustomizations.Add(bossCustomizationProfile2.bossIndex, bossCustomizationProfile2);
			}
			SetSelectedBossCustomizationProfile(GameModel.instance.playerModel.playerInfo.lastSelectedBossIndex);
			Dictionary<string, object> dictionary3 = dictionary["beardBoughtStatesDict"] as Dictionary<string, object>;
			foreach (string key22 in dictionary3.Keys)
			{
				bool boolFromDict = GHTool.GetBoolFromDict(key22, dictionary3);
				object @enum = GHTool.GetEnum(typeof(BeardID), key22);
				if (@enum != null)
				{
					BeardID key = (BeardID)@enum;
					beardBoughtStates.Add(key, boolFromDict);
				}
			}
			if (dictionary.ContainsKey("beardNewStatesDict"))
			{
				Dictionary<string, object> dictionary4 = dictionary["beardNewStatesDict"] as Dictionary<string, object>;
				foreach (string key23 in dictionary4.Keys)
				{
					bool boolFromDict2 = GHTool.GetBoolFromDict(key23, dictionary4);
					object enum2 = GHTool.GetEnum(typeof(BeardID), key23);
					if (enum2 != null)
					{
						BeardID key2 = (BeardID)enum2;
						beardNewStates.Add(key2, boolFromDict2);
					}
				}
			}
			Dictionary<string, object> dictionary5 = dictionary["bossBaseBoughtStatesDict"] as Dictionary<string, object>;
			foreach (string key24 in dictionary5.Keys)
			{
				bool boolFromDict3 = GHTool.GetBoolFromDict(key24, dictionary5);
				object enum3 = GHTool.GetEnum(typeof(BossBaseID), key24);
				if (enum3 != null)
				{
					BossBaseID key3 = (BossBaseID)enum3;
					bossBaseBoughtStates.Add(key3, boolFromDict3);
				}
			}
			if (dictionary.ContainsKey("bossBaseNewStatesDict"))
			{
				Dictionary<string, object> dictionary6 = dictionary["bossBaseNewStatesDict"] as Dictionary<string, object>;
				foreach (string key25 in dictionary6.Keys)
				{
					bool boolFromDict4 = GHTool.GetBoolFromDict(key25, dictionary6);
					object enum4 = GHTool.GetEnum(typeof(BossBaseID), key25);
					if (enum4 != null)
					{
						BossBaseID key4 = (BossBaseID)enum4;
						bossBaseNewStates.Add(key4, boolFromDict4);
					}
				}
			}
			Dictionary<string, object> dictionary7 = dictionary["clothingBoughtStatesDict"] as Dictionary<string, object>;
			foreach (string key26 in dictionary7.Keys)
			{
				bool boolFromDict5 = GHTool.GetBoolFromDict(key26, dictionary7);
				object enum5 = GHTool.GetEnum(typeof(ClothingID), key26);
				if (enum5 != null)
				{
					ClothingID key5 = (ClothingID)enum5;
					clothingBoughtStates.Add(key5, boolFromDict5);
				}
			}
			if (dictionary.ContainsKey("clothingNewStatesDict"))
			{
				Dictionary<string, object> dictionary8 = dictionary["clothingNewStatesDict"] as Dictionary<string, object>;
				foreach (string key27 in dictionary8.Keys)
				{
					bool boolFromDict6 = GHTool.GetBoolFromDict(key27, dictionary8);
					object enum6 = GHTool.GetEnum(typeof(ClothingID), key27);
					if (enum6 != null)
					{
						ClothingID key6 = (ClothingID)enum6;
						clothingNewStates.Add(key6, boolFromDict6);
					}
				}
			}
			Dictionary<string, object> dictionary9 = dictionary["shoeBoughtStatesDict"] as Dictionary<string, object>;
			foreach (string key28 in dictionary9.Keys)
			{
				bool boolFromDict7 = GHTool.GetBoolFromDict(key28, dictionary9);
				object enum7 = GHTool.GetEnum(typeof(ShoeID), key28);
				if (enum7 != null)
				{
					ShoeID key7 = (ShoeID)enum7;
					shoeBoughtStates.Add(key7, boolFromDict7);
				}
			}
			if (dictionary.ContainsKey("clothingNewStatesDict"))
			{
				Dictionary<string, object> dictionary10 = dictionary["shoeNewStatesDict"] as Dictionary<string, object>;
				foreach (string key29 in dictionary10.Keys)
				{
					bool boolFromDict8 = GHTool.GetBoolFromDict(key29, dictionary10);
					object enum8 = GHTool.GetEnum(typeof(ShoeID), key29);
					if (enum8 != null)
					{
						ShoeID key8 = (ShoeID)enum8;
						shoeNewStates.Add(key8, boolFromDict8);
					}
				}
			}
			Dictionary<string, object> dictionary11 = dictionary["eyeBoughtStatesDict"] as Dictionary<string, object>;
			foreach (string key30 in dictionary11.Keys)
			{
				bool boolFromDict9 = GHTool.GetBoolFromDict(key30, dictionary11);
				object enum9 = GHTool.GetEnum(typeof(EyeID), key30);
				if (enum9 != null)
				{
					EyeID key9 = (EyeID)enum9;
					eyeBoughtStates.Add(key9, boolFromDict9);
				}
			}
			if (dictionary.ContainsKey("eyeNewStatesDict"))
			{
				Dictionary<string, object> dictionary12 = dictionary["eyeNewStatesDict"] as Dictionary<string, object>;
				foreach (string key31 in dictionary12.Keys)
				{
					bool boolFromDict10 = GHTool.GetBoolFromDict(key31, dictionary12);
					object enum10 = GHTool.GetEnum(typeof(EyeID), key31);
					if (enum10 != null)
					{
						EyeID key10 = (EyeID)enum10;
						eyeNewStates.Add(key10, boolFromDict10);
					}
				}
			}
			Dictionary<string, object> dictionary13 = dictionary["glassesBoughtStatesDict"] as Dictionary<string, object>;
			foreach (string key32 in dictionary13.Keys)
			{
				bool boolFromDict11 = GHTool.GetBoolFromDict(key32, dictionary13);
				object enum11 = GHTool.GetEnum(typeof(GlassesID), key32);
				if (enum11 != null)
				{
					GlassesID key11 = (GlassesID)enum11;
					glassesBoughtStates.Add(key11, boolFromDict11);
				}
			}
			if (dictionary.ContainsKey("glassesNewStatesDict"))
			{
				Dictionary<string, object> dictionary14 = dictionary["glassesNewStatesDict"] as Dictionary<string, object>;
				foreach (string key33 in dictionary14.Keys)
				{
					bool boolFromDict12 = GHTool.GetBoolFromDict(key33, dictionary14);
					object enum12 = GHTool.GetEnum(typeof(GlassesID), key33);
					if (enum12 != null)
					{
						GlassesID key12 = (GlassesID)enum12;
						glassesNewStates.Add(key12, boolFromDict12);
					}
				}
			}
			Dictionary<string, object> dictionary15 = dictionary["hairBoughtStatesDict"] as Dictionary<string, object>;
			foreach (string key34 in dictionary15.Keys)
			{
				bool boolFromDict13 = GHTool.GetBoolFromDict(key34, dictionary15);
				object enum13 = GHTool.GetEnum(typeof(HairID), key34);
				if (enum13 != null)
				{
					HairID key13 = (HairID)enum13;
					hairBoughtStates.Add(key13, boolFromDict13);
				}
			}
			if (dictionary.ContainsKey("hairNewStatesDict"))
			{
				Dictionary<string, object> dictionary16 = dictionary["hairNewStatesDict"] as Dictionary<string, object>;
				foreach (string key35 in dictionary16.Keys)
				{
					bool boolFromDict14 = GHTool.GetBoolFromDict(key35, dictionary16);
					object enum14 = GHTool.GetEnum(typeof(HairID), key35);
					if (enum14 != null)
					{
						HairID key14 = (HairID)enum14;
						hairNewStates.Add(key14, boolFromDict14);
					}
				}
			}
			Dictionary<string, object> dictionary17 = dictionary["mouthBoughtStatesDict"] as Dictionary<string, object>;
			foreach (string key36 in dictionary17.Keys)
			{
				bool boolFromDict15 = GHTool.GetBoolFromDict(key36, dictionary17);
				object enum15 = GHTool.GetEnum(typeof(MouthID), key36);
				if (enum15 != null)
				{
					MouthID key15 = (MouthID)enum15;
					mouthBoughtStates.Add(key15, boolFromDict15);
				}
			}
			if (dictionary.ContainsKey("mouthNewStatesDict"))
			{
				Dictionary<string, object> dictionary18 = dictionary["mouthNewStatesDict"] as Dictionary<string, object>;
				foreach (string key37 in dictionary18.Keys)
				{
					bool boolFromDict16 = GHTool.GetBoolFromDict(key37, dictionary18);
					object enum16 = GHTool.GetEnum(typeof(MouthID), key37);
					if (enum16 != null)
					{
						MouthID key16 = (MouthID)enum16;
						mouthNewStates.Add(key16, boolFromDict16);
					}
				}
			}
			Dictionary<string, object> dictionary19 = dictionary["noseBoughtStatesDict"] as Dictionary<string, object>;
			foreach (string key38 in dictionary19.Keys)
			{
				bool boolFromDict17 = GHTool.GetBoolFromDict(key38, dictionary19);
				object enum17 = GHTool.GetEnum(typeof(NoseID), key38);
				if (enum17 != null)
				{
					NoseID key17 = (NoseID)enum17;
					noseBoughtStates.Add(key17, boolFromDict17);
				}
			}
			if (dictionary.ContainsKey("noseNewStatesDict"))
			{
				Dictionary<string, object> dictionary20 = dictionary["noseNewStatesDict"] as Dictionary<string, object>;
				foreach (string key39 in dictionary20.Keys)
				{
					bool boolFromDict18 = GHTool.GetBoolFromDict(key39, dictionary20);
					object enum18 = GHTool.GetEnum(typeof(NoseID), key39);
					if (enum18 != null)
					{
						NoseID key18 = (NoseID)enum18;
						noseNewStates.Add(key18, boolFromDict18);
					}
				}
			}
			Dictionary<string, object> dictionary21 = dictionary["hatBoughtStatesDict"] as Dictionary<string, object>;
			foreach (string key40 in dictionary21.Keys)
			{
				bool boolFromDict19 = GHTool.GetBoolFromDict(key40, dictionary21);
				object enum19 = GHTool.GetEnum(typeof(HatID), key40);
				if (enum19 != null)
				{
					HatID key19 = (HatID)enum19;
					hatBoughtStates.Add(key19, boolFromDict19);
				}
			}
			if (dictionary.ContainsKey("hatNewStatesDict"))
			{
				Dictionary<string, object> dictionary22 = dictionary["hatNewStatesDict"] as Dictionary<string, object>;
				foreach (string key41 in dictionary22.Keys)
				{
					bool boolFromDict20 = GHTool.GetBoolFromDict(key41, dictionary22);
					object enum20 = GHTool.GetEnum(typeof(HatID), key41);
					if (enum20 != null)
					{
						HatID key20 = (HatID)enum20;
						hatNewStates.Add(key20, boolFromDict20);
					}
				}
			}
		}
		LoadAllBossCustomizationInfo(null);
	}

	private void LoadAllBossCustomizationInfo(Dictionary<string, bool> iSavedNewCustomizations)
	{
		allBossVoiceInfo = new Dictionary<BossVoiceID, BossCustomizationInfo>();
		allBossBaseInfo = new Dictionary<BossBaseID, BossCustomizationInfo>();
		allClothingInfo = new Dictionary<ClothingID, BossCustomizationInfo>();
		allShoeInfo = new Dictionary<ShoeID, BossCustomizationInfo>();
		allBeardInfo = new Dictionary<BeardID, BossCustomizationInfo>();
		allEyeInfo = new Dictionary<EyeID, BossCustomizationInfo>();
		allHairInfo = new Dictionary<HairID, BossCustomizationInfo>();
		allHatInfo = new Dictionary<HatID, BossCustomizationInfo>();
		allMouthInfo = new Dictionary<MouthID, BossCustomizationInfo>();
		allNoseInfo = new Dictionary<NoseID, BossCustomizationInfo>();
		allGlassesInfo = new Dictionary<GlassesID, BossCustomizationInfo>();
		allBossCustomizationInfo = new List<BossCustomizationInfo>();
		List<BossCustomizationInfo>[] array = new List<BossCustomizationInfo>[GHConst.CUSTOMIZE_BOSS_CATEGORY_COUNT];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = new List<BossCustomizationInfo>();
		}
		string path = "Documents/BossCustomizationInfo";
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Can't load BossCustomizationInfo.txt");
		}
		string text = textAsset.text;
		string[] array2 = text.Split('\n');
		for (int j = 1; j < array2.Length; j++)
		{
			string text2 = array2[j];
			if (text2.Trim() == string.Empty)
			{
				continue;
			}
			string[] array3 = GHTool.ParseRow(text2);
			if (array3[0].Trim() == "Customization Category" || array3[0].Trim() == string.Empty)
			{
				continue;
			}
			string value = array3[0].Trim();
			object @enum = GHTool.GetEnum(typeof(BossCustomizationCategory), value);
			if (@enum == null)
			{
				continue;
			}
			BossCustomizationCategory bossCustomizationCategory = (BossCustomizationCategory)@enum;
			string value2 = array3[1].Trim();
			float costCoin = (float)Convert.ToDouble(array3[2]);
			float costDiamond = (float)Convert.ToDouble(array3[3]);
			int num = Convert.ToInt32(array3[4]);
			int num2 = Convert.ToInt32(array3[5]);
			bool iIsRatedR = false;
			if (num2 == 1)
			{
				iIsRatedR = true;
			}
			BossCustomizationInfo bossCustomizationInfo = null;
			switch (bossCustomizationCategory)
			{
			case BossCustomizationCategory.Beard:
			{
				object enum6 = GHTool.GetEnum(typeof(BeardID), value2);
				if (enum6 == null)
				{
					continue;
				}
				bool flag6 = false;
				if (num < 0)
				{
					flag6 = true;
				}
				if (beardBoughtStates.ContainsKey((BeardID)enum6))
				{
					flag6 = beardBoughtStates[(BeardID)enum6];
				}
				else
				{
					beardBoughtStates.Add((BeardID)enum6, flag6);
				}
				bool flag7 = false;
				if (beardNewStates.ContainsKey((BeardID)enum6))
				{
					flag7 = beardNewStates[(BeardID)enum6];
				}
				else
				{
					beardNewStates.Add((BeardID)enum6, flag7);
				}
				bossCustomizationInfo = new BossCustomizationInfo(costCoin, costDiamond, flag6, num, iIsRatedR, (BeardID)enum6, flag7);
				allBeardInfo.Add((BeardID)enum6, bossCustomizationInfo);
				break;
			}
			case BossCustomizationCategory.BossBase:
			{
				object enum4 = GHTool.GetEnum(typeof(BossBaseID), value2);
				if (enum4 == null)
				{
					continue;
				}
				bool flag3 = false;
				if (num < 0)
				{
					flag3 = true;
				}
				if (bossBaseBoughtStates.ContainsKey((BossBaseID)enum4))
				{
					flag3 = bossBaseBoughtStates[(BossBaseID)enum4];
				}
				else
				{
					bossBaseBoughtStates.Add((BossBaseID)enum4, flag3);
				}
				bool flag4 = false;
				if (bossBaseNewStates.ContainsKey((BossBaseID)enum4))
				{
					flag4 = bossBaseNewStates[(BossBaseID)enum4];
				}
				else
				{
					bossBaseNewStates.Add((BossBaseID)enum4, flag4);
				}
				bossCustomizationInfo = new BossCustomizationInfo(costCoin, costDiamond, flag3, num, iIsRatedR, (BossBaseID)enum4, flag4);
				allBossBaseInfo.Add((BossBaseID)enum4, bossCustomizationInfo);
				break;
			}
			case BossCustomizationCategory.BossVoice:
			{
				object enum7 = GHTool.GetEnum(typeof(BossVoiceID), value2);
				if (enum7 == null)
				{
					continue;
				}
				bool iIsNew = false;
				bossCustomizationInfo = new BossCustomizationInfo(costCoin, costDiamond, iIsBought: true, num, iIsRatedR, (BossVoiceID)enum7, iIsNew);
				allBossVoiceInfo.Add((BossVoiceID)enum7, bossCustomizationInfo);
				break;
			}
			case BossCustomizationCategory.Clothing:
			{
				object enum5 = GHTool.GetEnum(typeof(ClothingID), value2);
				if (enum5 == null)
				{
					continue;
				}
				bool iIsBought3 = false;
				if (num < 0)
				{
					iIsBought3 = true;
				}
				else if (clothingBoughtStates.ContainsKey((ClothingID)enum5))
				{
					iIsBought3 = clothingBoughtStates[(ClothingID)enum5];
				}
				bool flag5 = false;
				if (clothingNewStates.ContainsKey((ClothingID)enum5))
				{
					flag5 = clothingNewStates[(ClothingID)enum5];
				}
				else
				{
					clothingNewStates.Add((ClothingID)enum5, flag5);
				}
				bossCustomizationInfo = new BossCustomizationInfo(costCoin, costDiamond, iIsBought3, num, iIsRatedR, (ClothingID)enum5, flag5);
				allClothingInfo.Add((ClothingID)enum5, bossCustomizationInfo);
				break;
			}
			case BossCustomizationCategory.Eye:
			{
				object enum8 = GHTool.GetEnum(typeof(EyeID), value2);
				if (enum8 == null)
				{
					continue;
				}
				bool iIsBought4 = false;
				if (num < 0)
				{
					iIsBought4 = true;
				}
				else if (eyeBoughtStates.ContainsKey((EyeID)enum8))
				{
					iIsBought4 = eyeBoughtStates[(EyeID)enum8];
				}
				bool flag8 = false;
				if (eyeNewStates.ContainsKey((EyeID)enum8))
				{
					flag8 = eyeNewStates[(EyeID)enum8];
				}
				else
				{
					eyeNewStates.Add((EyeID)enum8, flag8);
				}
				bossCustomizationInfo = new BossCustomizationInfo(costCoin, costDiamond, iIsBought4, num, iIsRatedR, (EyeID)enum8, flag8);
				allEyeInfo.Add((EyeID)enum8, bossCustomizationInfo);
				break;
			}
			case BossCustomizationCategory.Hair:
			{
				object enum3 = GHTool.GetEnum(typeof(HairID), value2);
				if (enum3 == null)
				{
					continue;
				}
				bool iIsBought2 = false;
				if (num < 0)
				{
					iIsBought2 = true;
				}
				else if (hairBoughtStates.ContainsKey((HairID)enum3))
				{
					iIsBought2 = hairBoughtStates[(HairID)enum3];
				}
				bool flag2 = false;
				if (hairNewStates.ContainsKey((HairID)enum3))
				{
					flag2 = hairNewStates[(HairID)enum3];
				}
				else
				{
					hairNewStates.Add((HairID)enum3, flag2);
				}
				bossCustomizationInfo = new BossCustomizationInfo(costCoin, costDiamond, iIsBought2, num, iIsRatedR, (HairID)enum3, flag2);
				allHairInfo.Add((HairID)enum3, bossCustomizationInfo);
				break;
			}
			case BossCustomizationCategory.Hat:
			{
				object enum10 = GHTool.GetEnum(typeof(HatID), value2);
				if (enum10 == null)
				{
					continue;
				}
				bool iIsBought6 = false;
				if (num < 0)
				{
					iIsBought6 = true;
				}
				else if (hatBoughtStates.ContainsKey((HatID)enum10))
				{
					iIsBought6 = hatBoughtStates[(HatID)enum10];
				}
				bool flag10 = false;
				if (hatNewStates.ContainsKey((HatID)enum10))
				{
					flag10 = hatNewStates[(HatID)enum10];
				}
				else
				{
					hatNewStates.Add((HatID)enum10, flag10);
				}
				bossCustomizationInfo = new BossCustomizationInfo(costCoin, costDiamond, iIsBought6, num, iIsRatedR, (HatID)enum10, flag10);
				allHatInfo.Add((HatID)enum10, bossCustomizationInfo);
				break;
			}
			case BossCustomizationCategory.Mouth:
			{
				object enum12 = GHTool.GetEnum(typeof(MouthID), value2);
				if (enum12 == null)
				{
					continue;
				}
				bool iIsBought8 = false;
				if (num < 0)
				{
					iIsBought8 = true;
				}
				else if (mouthBoughtStates.ContainsKey((MouthID)enum12))
				{
					iIsBought8 = mouthBoughtStates[(MouthID)enum12];
				}
				bool flag12 = false;
				if (mouthNewStates.ContainsKey((MouthID)enum12))
				{
					flag12 = mouthNewStates[(MouthID)enum12];
				}
				else
				{
					mouthNewStates.Add((MouthID)enum12, flag12);
				}
				bossCustomizationInfo = new BossCustomizationInfo(costCoin, costDiamond, iIsBought8, num, iIsRatedR, (MouthID)enum12, flag12);
				allMouthInfo.Add((MouthID)enum12, bossCustomizationInfo);
				break;
			}
			case BossCustomizationCategory.Nose:
			{
				object enum9 = GHTool.GetEnum(typeof(NoseID), value2);
				if (enum9 == null)
				{
					continue;
				}
				bool iIsBought5 = false;
				if (num < 0)
				{
					iIsBought5 = true;
				}
				else if (noseBoughtStates.ContainsKey((NoseID)enum9))
				{
					iIsBought5 = noseBoughtStates[(NoseID)enum9];
				}
				bool flag9 = false;
				if (noseNewStates.ContainsKey((NoseID)enum9))
				{
					flag9 = noseNewStates[(NoseID)enum9];
				}
				else
				{
					noseNewStates.Add((NoseID)enum9, flag9);
				}
				bossCustomizationInfo = new BossCustomizationInfo(costCoin, costDiamond, iIsBought5, num, iIsRatedR, (NoseID)enum9, flag9);
				allNoseInfo.Add((NoseID)enum9, bossCustomizationInfo);
				break;
			}
			case BossCustomizationCategory.Shoe:
			{
				object enum11 = GHTool.GetEnum(typeof(ShoeID), value2);
				if (enum11 == null)
				{
					continue;
				}
				bool iIsBought7 = false;
				if (num < 0)
				{
					iIsBought7 = true;
				}
				else if (shoeBoughtStates.ContainsKey((ShoeID)enum11))
				{
					iIsBought7 = shoeBoughtStates[(ShoeID)enum11];
				}
				bool flag11 = false;
				if (shoeNewStates.ContainsKey((ShoeID)enum11))
				{
					flag11 = shoeNewStates[(ShoeID)enum11];
				}
				else
				{
					shoeNewStates.Add((ShoeID)enum11, flag11);
				}
				bossCustomizationInfo = new BossCustomizationInfo(costCoin, costDiamond, iIsBought7, num, iIsRatedR, (ShoeID)enum11, flag11);
				allShoeInfo.Add((ShoeID)enum11, bossCustomizationInfo);
				break;
			}
			case BossCustomizationCategory.Glasses:
			{
				object enum2 = GHTool.GetEnum(typeof(GlassesID), value2);
				if (enum2 == null)
				{
					continue;
				}
				bool iIsBought = false;
				if (num < 0)
				{
					iIsBought = true;
				}
				else if (glassesBoughtStates.ContainsKey((GlassesID)enum2))
				{
					iIsBought = glassesBoughtStates[(GlassesID)enum2];
				}
				bool flag = false;
				if (glassesNewStates.ContainsKey((GlassesID)enum2))
				{
					flag = glassesNewStates[(GlassesID)enum2];
				}
				else
				{
					glassesNewStates.Add((GlassesID)enum2, flag);
				}
				bossCustomizationInfo = new BossCustomizationInfo(costCoin, costDiamond, iIsBought, num, iIsRatedR, (GlassesID)enum2, flag);
				allGlassesInfo.Add((GlassesID)enum2, bossCustomizationInfo);
				break;
			}
			}
			if (bossCustomizationInfo != null)
			{
				allBossCustomizationInfo.Add(bossCustomizationInfo);
				array[(int)bossCustomizationCategory].Add(bossCustomizationInfo);
			}
		}
		for (int k = 0; k < GHConst.CUSTOMIZE_BOSS_CATEGORY_COUNT; k++)
		{
			List<BossCustomizationInfo> list = array[k];
			bossCustomizationInfoOrder[k] = list.ToArray();
		}
		if (GameModel.isTestMode)
		{
			Debug.Log("Boss Model initilized " + allBossCustomizationInfo.Count + " customziation infos");
		}
	}

	private void LoadAllBossText()
	{
		string path = "Documents/BossText";
		TextAsset textAsset = (TextAsset)Resources.Load(path, typeof(TextAsset));
		if (textAsset == null)
		{
			Debug.LogError("Can't load BossInfo.txt");
		}
		string text = textAsset.text;
		string[] array = text.Split('\n');
		int num = 3;
		BossTextID iBossText = BossTextID.None;
		int num2 = 0;
		List<string>[] array2 = new List<string>[GHConst.LANGUAGE_COUNT];
		for (int i = 0; i < GHConst.LANGUAGE_COUNT; i++)
		{
			List<string> list = new List<string>();
			array2[i] = list;
		}
		for (int j = 1; j < array.Length; j++)
		{
			string text2 = array[j];
			if (text2.Trim() == string.Empty)
			{
				continue;
			}
			string[] array3 = GHTool.ParseRow(text2);
			if (array3[0].Trim() == "TextKey" || array3[num].Trim() == string.Empty)
			{
				continue;
			}
			string text3 = array3[0];
			if (text3.Equals(string.Empty))
			{
				num2++;
			}
			else
			{
				for (int k = 0; k < GHConst.LANGUAGE_COUNT; k++)
				{
					string bossTextKey = GetBossTextKey(iBossText, (Language)k);
					if (!allBossText.ContainsKey(bossTextKey))
					{
						allBossText.Add(bossTextKey, array2[k].ToArray());
						array2[k].Clear();
					}
				}
				object @enum = GHTool.GetEnum(typeof(BossTextID), text3);
				if (@enum == null)
				{
					Debug.LogWarning("can't find " + text3);
				}
				else
				{
					iBossText = (BossTextID)@enum;
				}
				num2 = 0;
			}
			if (!GameModel.IsRatedR() && array3[2] != string.Empty)
			{
				continue;
			}
			for (int l = 0; l < GHConst.LANGUAGE_COUNT; l++)
			{
				if (array3[l + num] != string.Empty)
				{
					array2[l].Add(array3[l + num]);
				}
			}
		}
		for (int m = 0; m < 9; m++)
		{
			allBossText.Add(GetBossTextKey(iBossText, (Language)m), array2[m].ToArray());
		}
		if (GameModel.isTestMode)
		{
			Debug.Log("Text initialized with " + allBossText.Count + " entries");
		}
	}

	public string GetBossTextKey(BossTextID iBossText, Language iLanguage)
	{
		return iBossText.ToString() + "_" + iLanguage;
	}

	public string GetRandomBossText(BossTextID iBossText)
	{
		string result = string.Empty;
		string bossTextKey = GetBossTextKey(iBossText, GameModel.language);
		if (allBossText.ContainsKey(bossTextKey))
		{
			string[] array = allBossText[bossTextKey];
			int num = array.Length;
			if (num > 0)
			{
				result = array[UnityEngine.Random.Range(0, num)];
			}
		}
		return result;
	}

	public string GetBossText(BossTextID iBossText, int iQuoteID)
	{
		return allBossText[GetBossTextKey(iBossText, GameModel.language)][iQuoteID];
	}

	public BossCustomizationInfo[] GetBossCustomizationList(BossCustomizationCategory category)
	{
		return bossCustomizationInfoOrder[(int)category];
	}

	public int GetBossCustomizationCount()
	{
		return allUserBossCustomizations.Count;
	}

	public BossCustomizationProfile GetCurrentBossCustomizationProfile()
	{
		return currentSelectedBoss;
	}

	public BossCustomizationProfile GetBossCustomizationProfile(int index)
	{
		BossCustomizationProfile value = null;
		allUserBossCustomizations.TryGetValue(index, out value);
		return value;
	}

	public int GetTotalBossCustomizationProfiles()
	{
		return allUserBossCustomizations.Count;
	}

	public BossCustomizationProfile AddNewCustomizationProfile(bool selectNewProfile)
	{
		GameModel.instance.saveModel.SetNeedToSaveBossModel();
		BossCustomizationProfile bossCustomizationProfile = new BossCustomizationProfile(iJoe: false);
		bossCustomizationProfile.UpdateIndex(allUserBossCustomizations.Count);
		allUserBossCustomizations.Add(bossCustomizationProfile.bossIndex, bossCustomizationProfile);
		if (selectNewProfile)
		{
			currentSelectedBoss = bossCustomizationProfile;
		}
		return bossCustomizationProfile;
	}

	public void SetSelectedBossCustomizationProfile(int bossIndex)
	{
		if (allUserBossCustomizations.ContainsKey(bossIndex))
		{
			allUserBossCustomizations.TryGetValue(bossIndex, out currentSelectedBoss);
		}
	}

	public bool PurchaseCustomization(BossCustomizationInfo iBCI, bool iInstantDiamondBuy)
	{
		if (iBCI.isBought)
		{
			MonoBehaviour.print("Already Bought");
			return false;
		}
		bool flag = false;
		if (iInstantDiamondBuy)
		{
			flag = IAPController.instance.CheckIfHaveEnoughToSpend(iIsDiamond: true, iBCI.GetInstantDiamondBuyCost(), IAPConvertType.BossCustomization, iBCI.bossCustomizationCategory.ToString());
			if (flag)
			{
				GameModel.instance.SpendDiamonds(iBCI.GetInstantDiamondBuyCost());
			}
		}
		else if (iBCI.IsCostDiamonds())
		{
			flag = IAPController.instance.CheckIfHaveEnoughToSpend(iIsDiamond: true, iBCI.costDiamond, IAPConvertType.BossCustomization, iBCI.bossCustomizationCategory.ToString());
			if (flag)
			{
				GameModel.instance.SpendDiamonds(iBCI.costDiamond);
			}
		}
		else
		{
			flag = IAPController.instance.CheckIfHaveEnoughToSpend(iIsDiamond: false, iBCI.costCoin, IAPConvertType.BossCustomization, iBCI.bossCustomizationCategory.ToString());
			if (flag)
			{
				GameModel.instance.SpendCoins(iBCI.costCoin);
			}
		}
		if (flag)
		{
			iBCI.BuyCustomization();
			if (iInstantDiamondBuy)
			{
				iBCI.UnlockCustomization();
			}
			switch (iBCI.bossCustomizationCategory)
			{
			case BossCustomizationCategory.Beard:
				beardBoughtStates[iBCI.GetBeardID()] = true;
				break;
			case BossCustomizationCategory.BossBase:
				bossBaseBoughtStates[iBCI.GetBossBaseID()] = true;
				break;
			case BossCustomizationCategory.Eye:
				eyeBoughtStates[iBCI.GetEyeID()] = true;
				break;
			case BossCustomizationCategory.Clothing:
				clothingBoughtStates[iBCI.GetClothingID()] = true;
				break;
			case BossCustomizationCategory.Glasses:
				glassesBoughtStates[iBCI.GetGlassesID()] = true;
				break;
			case BossCustomizationCategory.Hair:
				hairBoughtStates[iBCI.GetHairID()] = true;
				break;
			case BossCustomizationCategory.Hat:
				hatBoughtStates[iBCI.GetHatID()] = true;
				break;
			case BossCustomizationCategory.Mouth:
				mouthBoughtStates[iBCI.GetMouthID()] = true;
				break;
			case BossCustomizationCategory.Nose:
				noseBoughtStates[iBCI.GetNoseID()] = true;
				break;
			case BossCustomizationCategory.Shoe:
				shoeBoughtStates[iBCI.GetShoeID()] = true;
				break;
			}
		}
		return flag;
	}
}
