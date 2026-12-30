using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class GuiWhiteboard : MonoBehaviour 
{
	private WhiteboardController whiteboardController;
	private GUIStyle textStyle;
	private Vector2 scrollViewVector = Vector2.zero;
	private int selectedLectureIndex;
    private bool showMenu = true;

    private static string TextFor(string key)
    {
        var language = GEAR.Localization.LanguageManager.Instance;
        return language ? language.GetString(key) : key;
    }

    private static string LectureTitle(Lecture lecture)
    {
        var key = lecture.Name switch
        {
            "Falling Coil" => "FallingCoil",
            "Electric Field" => "WBElectric",
            "Tesla Transformator" => "WBTesla",
            "Van De Graaff Generator" => "WBGenerator",
            _ => lecture.Name
        };
        return TextFor(key);
    }

    // Preserve the source plate. Display its translated legend beside it.
    private void DrawLegend()
    {
        var lecture = whiteboardController.SelectedLecture;
        var index = whiteboardController.CurrentContentIndex;
        if (!lecture || index < 0 || index >= lecture.Contents.Count) return;
        var plate = lecture.Contents[index];
        var language = GEAR.Localization.LanguageManager.Instance;
        if (!language) return;
        var key = plate ? "WB " + plate.name : "WB unavailable";
        if (!language.Translations.ContainsKey(key)) return;
        var legend = new GUIContent(language.GetString(key));
        var style = new GUIStyle(GUI.skin.box) { wordWrap = true, alignment = TextAnchor.MiddleLeft };
        var width = Mathf.Min(250f, Screen.width * .28f);
        var height = style.CalcHeight(legend, width);
        GUI.Label(new Rect(Mathf.Min(Screen.width / 2f + 320, Screen.width - width - 8),
            Screen.height - height - 14, width, height), legend, style);
    }

    private string[] LectureNames => whiteboardController.Lectures.Select(LectureTitle).ToArray();

	public void Start () 
	{
	    Cursor.lockState = CursorLockMode.None;
	    // Define GUI style
	    textStyle = new GUIStyle("label") {alignment = TextAnchor.MiddleCenter};

	    // Find Whiteboard GameObject in the scene
	    var whiteboard = GameObject.FindGameObjectWithTag("WhiteboardPlane");
	    if (null == whiteboard)
	    {
	        throw new System.ArgumentNullException("No WhiteboardPlane GameObject found");
	    }
	    whiteboardController = whiteboard.GetComponent<WhiteboardController>();
	    if (null == whiteboardController)
	    {
	        throw new System.ArgumentNullException("No WhiteboardController script attached to WhiteboardPlane GameObject");
	    }
    }

    public void ShowMenu()
    {
        showMenu = !showMenu;
    }

    public void HideMenu()
    {
	    showMenu = false;
    }

    public void OnGUI()
	{
		// Show navigation information on the middle lower screen
		if (null != whiteboardController && 
		    null != whiteboardController.SelectedLecture &&
		    null != whiteboardController.SelectedLecture.Contents)
		{
			GUI.Label (new Rect (Screen.width / 2f - 50, Screen.height - 60f, 100f, 50f),
                $"{whiteboardController.CurrentContentIndex + 1}/{whiteboardController.SelectedLecture.Contents.Count}", textStyle);
		}

		if (whiteboardController) DrawLegend();

        // Show lecture menu when activated
		if (showMenu)
		{
			// Begin the ScrollView
			scrollViewVector = GUI.BeginScrollView (
                new Rect (Screen.width / 2f + 320, 50f, 280, Screen.height - 125f), 
                scrollViewVector, 
                new Rect (0f, 0f, 260, 1000));

			// Put something inside the ScrollView
			GUILayout.BeginArea (new Rect (0, 0, 250, 1000f));
			GUILayout.Box(TextFor("WBChoose"));
			selectedLectureIndex = GUILayout.SelectionGrid (selectedLectureIndex, LectureNames, 1);
			GUILayout.EndArea ();

			// End the ScrollView
			GUI.EndScrollView ();
		}

		if (GUI.changed)
		{
			Debug.Log("Selected Lecture Index: " + selectedLectureIndex);
			if(null != whiteboardController)
			{
				showMenu = false;
				whiteboardController.SelectLecture(selectedLectureIndex);
				whiteboardController.Refresh();
			}
		}

	}
}
