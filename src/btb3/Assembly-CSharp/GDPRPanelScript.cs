using UnityEngine;
using UnityEngine.UI;

public class GDPRPanelScript : MonoBehaviour
{
	public tk2dButton yesButton;

	public tk2dButton noButton;

	public Text title;

	public Text description;

	public Text yesButtonText;

	public Text noButtonText;

	private string titleString = string.Empty;

	private string descriptionString = string.Empty;

	private string yesString = string.Empty;

	private string noString = string.Empty;

	public bool playClickSound = true;

	protected virtual void Awake()
	{
	}

	protected virtual void Start()
	{
		SetLocalizations();
		yesButton.viewCamera = Camera.main;
		yesButton.ButtonPressedEvent += YesButtonHandler;
		noButton.ButtonPressedEvent += NoButtonHandler;
		string empty = string.Empty;
		switch (Application.systemLanguage)
		{
		case SystemLanguage.ChineseSimplified:
		case SystemLanguage.ChineseTraditional:
			empty = "隱私條款";
			break;
		case SystemLanguage.Japanese:
			empty = "個人情報保護方針";
			break;
		case SystemLanguage.Swedish:
			empty = "Integritetspolicy";
			break;
		case SystemLanguage.French:
			empty = "Politique de Confidentialité";
			break;
		case SystemLanguage.German:
			empty = "Datenschutz-Bestimmungen";
			break;
		case SystemLanguage.Spanish:
			empty = "Política de Privacidad";
			break;
		case SystemLanguage.Korean:
			empty = "개인 정보 정책";
			break;
		case SystemLanguage.Russian:
			empty = "политика конфиденциальности";
			break;
		case SystemLanguage.Italian:
			empty = "Politica sulla Riservatezza";
			break;
		case SystemLanguage.Danish:
			empty = "Fortrolighedspolitik";
			break;
		case SystemLanguage.Dutch:
			empty = "Privacybeleid";
			break;
		case SystemLanguage.Turkish:
			empty = "Gizlilik Politikası";
			break;
		case SystemLanguage.Norwegian:
			empty = "Personvernregler";
			break;
		case SystemLanguage.Portuguese:
			empty = "Política de Privacidade";
			break;
		default:
			empty = "Privacy Policy";
			break;
		}
		title.text = empty;
		switch (Application.systemLanguage)
		{
		case SystemLanguage.ChineseSimplified:
		case SystemLanguage.ChineseTraditional:
			empty = "我已經閱讀並且接受Game Hive的數據收集條款，隱私條款，以及服務條款。";
			break;
		case SystemLanguage.Japanese:
			empty = "私はGame Hiveのプライバシーポリシー、利用規約、およびEULAを読み、同意します。";
			break;
		case SystemLanguage.Swedish:
			empty = "Jag har läst och accepterar Privacy Policy, användarvillkoren och EULA.";
			break;
		case SystemLanguage.French:
			empty = "J'ai lu et accepte la polique de collecte des données, de confidentialité et les conditions d'utilisation de Game Hive.";
			break;
		case SystemLanguage.German:
			empty = "Ich habe die Datenschutzbestimmungen von Game Hive, die Nutzungsbedingungen und die EULA gelesen und akzeptiere sie.";
			break;
		case SystemLanguage.Spanish:
			empty = "He leído y aceptado la Política de Recabación de Datos de Game Hive, así como la Política de Privacidad , y los Terminos de Servicios.";
			break;
		case SystemLanguage.Korean:
			empty = "본인은 Game Hive 개인 정보 취급 방침, 서비스 약관 및 EULA를 읽고 동의합니다.";
			break;
		case SystemLanguage.Russian:
			empty = "Я прочитал и согласен с Политикой конфиденциальности, Пользовательским соглашением, Условиями обслуживания и Лицензионным соглашением Game Hive.";
			break;
		case SystemLanguage.Italian:
			empty = "Ho letto e acconsento alle Norme sulla Raccolta Rati di Game Hive, le Norme sulla Privacy e i Termini di Servizio.";
			break;
		case SystemLanguage.Danish:
			empty = "Jeg har læst og accepteret Game Hives dataindsamling, fortrolighedspolitik og vilkår for service";
			break;
		case SystemLanguage.Dutch:
			empty = "Ik heb het Game Hive Gegevensverzamelbeleid, Privacybeleid en de Servicevoorwaarden gelezen en geaccepteerd";
			break;
		case SystemLanguage.Turkish:
			empty = "Game Hive Gizlilik Politikası'nı, Hizmet Şartlarını ve EULA'yı okudum ve kabul ediyorum.";
			break;
		case SystemLanguage.Norwegian:
			empty = "Jeg har lest og aksepterer Privacy Policy, vilkårene for bruk og EULA. ";
			break;
		case SystemLanguage.Portuguese:
			empty = "Li e aceito a Política de Privacidade do Game Hive, os Termos de Serviço e o EULA.";
			break;
		default:
			empty = "This game utilizes third party advertising and analytics services. These services require the use of an advertising identifier to show you ads. They also track in game behaviour so we can improve the game. For more information please read our privacy policy and be sure you agree to all policies before continuing.";
			break;
		}
		description.text = empty;
		switch (Application.systemLanguage)
		{
		case SystemLanguage.ChineseSimplified:
		case SystemLanguage.ChineseTraditional:
			empty = "閱讀更多";
			break;
		case SystemLanguage.Japanese:
			empty = "続きを読む";
			break;
		case SystemLanguage.Swedish:
			empty = "Läs mer";
			break;
		case SystemLanguage.French:
			empty = "En savoir plus";
			break;
		case SystemLanguage.German:
			empty = "Weiterlesen";
			break;
		case SystemLanguage.Spanish:
			empty = "Leer más";
			break;
		case SystemLanguage.Korean:
			empty = "더 읽기";
			break;
		case SystemLanguage.Russian:
			empty = "Прочитать больше";
			break;
		case SystemLanguage.Italian:
			empty = "Leggi ancora";
			break;
		case SystemLanguage.Danish:
			empty = "Læs mere";
			break;
		case SystemLanguage.Dutch:
			empty = "Lees meer";
			break;
		case SystemLanguage.Turkish:
			empty = "Daha fazla oku";
			break;
		case SystemLanguage.Norwegian:
			empty = "Les mer";
			break;
		case SystemLanguage.Portuguese:
			empty = "Consulte Mais informação";
			break;
		default:
			empty = "Read More";
			break;
		}
		noButtonText.text = empty;
		switch (Application.systemLanguage)
		{
		case SystemLanguage.ChineseSimplified:
		case SystemLanguage.ChineseTraditional:
			empty = "接受";
			break;
		case SystemLanguage.Japanese:
			empty = "同意する";
			break;
		case SystemLanguage.Swedish:
			empty = "Acceptera";
			break;
		case SystemLanguage.French:
			empty = "Accepter";
			break;
		case SystemLanguage.German:
			empty = "Akzeptieren";
			break;
		case SystemLanguage.Spanish:
			empty = "Aceptar";
			break;
		case SystemLanguage.Korean:
			empty = "동의";
			break;
		case SystemLanguage.Russian:
			empty = "принять";
			break;
		case SystemLanguage.Italian:
			empty = "Accettare";
			break;
		case SystemLanguage.Danish:
			empty = "Accepter";
			break;
		case SystemLanguage.Dutch:
			empty = "Accepteren";
			break;
		case SystemLanguage.Turkish:
			empty = "Kabul etmek";
			break;
		case SystemLanguage.Norwegian:
			empty = "Aksepterer";
			break;
		case SystemLanguage.Portuguese:
			empty = "Aceitar";
			break;
		default:
			empty = "Accept";
			break;
		}
		yesButtonText.text = empty;
	}

	private void OnDestroy()
	{
	}

	protected virtual void YesButtonHandler(tk2dButton iButton)
	{
		if ((bool)LoadingModel.instance)
		{
			LoadingModel.instance.SetPrivacyAccepted();
		}
		Object.Destroy(base.gameObject);
	}

	protected virtual void NoButtonHandler(tk2dButton iButton)
	{
		Application.OpenURL("https://www.gamehive.com/privacy");
	}

	private void SetLocalizations()
	{
		titleString = "title";
		descriptionString = "desc";
		yesString = "yes";
		noString = "no";
		title.text = titleString;
		description.text = descriptionString;
		yesButtonText.text = yesString;
		noButtonText.text = noString;
	}
}
