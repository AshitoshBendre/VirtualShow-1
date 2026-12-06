using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
public class JobDisplay : MonoBehaviour
{
    [SerializeField] Text JobTitleText;
    [SerializeField] Text JobDescriptionText;
    [SerializeField] Text JobYearOfExpertiseText;
    [SerializeField] Text JobLocationText;
    [SerializeField] Text JobSalaryText;
    [SerializeField] Text JobNoticePeriodText;

    [SerializeField] Button ApplyBtn;
    [SerializeField] Fader SuccessfullyAppliedFader;
    [SerializeField] Fader JobDescriptionFader;

    private string applyLink;
    private const string ApiKey = "vbe_YwBDr0Jmu8JjBFwFRCVEoI3rSZpPchNekS9LiM4Wdg9OtiXE";

    private void Awake()
    {
        JobDescriptionFader = GetComponent<Fader>();
    }

    private void OnEnable()
    {
        ApplyBtn.onClick.AddListener(OnApplyBtn);
    }

    public void SetJobData(string title, string description, string yearOfExpertise,string apply,string location,string salary,string noticePeriod)
    {
        JobTitleText.text = title;
        JobDescriptionText.text = description;
        JobYearOfExpertiseText.text = yearOfExpertise;
        JobLocationText.text = location;
        JobSalaryText.text = salary;
        JobNoticePeriodText.text = noticePeriod;
        applyLink = apply;
    }

    private void OnApplyBtn()
    {
        StartCoroutine(ApplyForJob(GameManager.s_Instance.GetUserTokken(), applyLink));
    }
    
    public IEnumerator ApplyForJob(string token,string API_URL)
    {
        using (UnityWebRequest request =
               new UnityWebRequest(API_URL, UnityWebRequest.kHttpVerbPOST))
        {
            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader("x-api-key", ApiKey);
            request.SetRequestHeader("Authorization", "Bearer " + token);

            yield return request.SendWebRequest();

            Debug.Log("Status Code: " + request.responseCode);
            Debug.Log("Response: " + request.downloadHandler.text);

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Request failed: " + request.error);
            }
            else
            {
                SuccessfullyAppliedFader.FadeOut();
                JobDescriptionFader.FadeIn();
                GameManager.s_Instance.GetAppliedJobs();
            }
        }
    }
}
