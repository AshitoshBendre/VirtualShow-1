using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Networking;
using UnityEngine.UI;

public class InteractionHandler : MonoBehaviour
{
    [Header("Stall Data")] [SerializeField]
    int StallIndex;

    [Header("Texts")] [SerializeField] Text m_CompanyNameText;
    [SerializeField] Text m_DescriptionText;

    [Header("Button Elements")]
    [SerializeField] Button m_PlayButton;
    [SerializeField] Button m_PDFButton;
    [SerializeField] Button m_FacebookButton;
    [SerializeField] Button m_InstagramButton;
    [SerializeField] Button m_LinkedInButton;
    [SerializeField] Button m_XButton;

    [Header("Thumbnail Elements")] [SerializeField]
    RawImage m_PlayButtonThumbnail;

    [SerializeField] RawImage m_PDFButtonThumbnail;

    [Header("Logo Elements")] [SerializeField]
    Material m_SqaureLogoMaterial;

    [SerializeField] Material m_RectangleLogoMaterial;

    [Header("Interaction Settings")] [SerializeField]
    float Threshold = 6;

    [SerializeField] ButtonAnimation m_btnAnim;
    [SerializeField] UnityEvent m_EntryEvent;
    [SerializeField] UnityEvent m_ExitEvent;
    [SerializeField] UnityEvent m_ButtonEvent;

    [Header("Jobs")] [SerializeField] Button[] m_listingJobs;
    [SerializeField] List<EventJobsData> m_eventJobs;


    [Header("JOBS Integration")] public JobDisplay m_jobDisplay;
    public GameObject jobListing;
    public Button m_jobButton;
    public Button m_jobCloseButton;
    public Fader panelFader;
    public Fader jobFader;
    public Fader jobDescriptionFader;
    public Fader JobAlreadyAppliedFader;


    string YoutubeLink;
    string YoutubeThumbnailLink;
    string BrochureLink;
    string BrochureThumbnailLink;
    string LogoSquare;
    string LogoRectangle;
    
    [Header("Socials")]
    string facebookLink;
    string instagramLink;
    string linkedinLink;
    string Xlink;
    
    
    
    private void Awake()
    {
        JobIntegrationInitialization();
        if (m_PlayButton == null || m_PDFButton == null)
        {
            Debug.LogError("Buttons are not assigned in the inspector.");
            return;
        }

        m_PlayButton.onClick.AddListener(YouTubeButton);
        m_PDFButton.onClick.AddListener(PDFButton);

        if (m_FacebookButton == null || m_InstagramButton == null || m_LinkedInButton == null || m_XButton == null)
        {
            Debug.LogError("Social Buttons are not assigned in the inspector.");
            return;
        }
        m_FacebookButton.onClick.AddListener(FaceBookButton);
        m_InstagramButton.onClick.AddListener(InstagramButton);
        m_LinkedInButton.onClick.AddListener(LinkedinButton);
        m_XButton.onClick.AddListener(XButton);

    }

    [ContextMenu("JobIntegrationTest")]
    public void JobIntegrationInitialization()
    {
        if (jobListing == null)
            return;

        m_listingJobs = new Button[jobListing.transform.childCount];

        int index = 0;

        foreach (Transform child in jobListing.transform)
        {
            Debug.Log(child.name);
            m_listingJobs[index] = child.GetComponent<Button>();
            index++;
        }

        m_jobButton.onClick.AddListener(() =>
            {
                panelFader.FadeIn();
                jobFader.FadeOut();
                RectTransform rect = jobFader.GetComponent<RectTransform>();
                rect.localPosition = Vector3.zero;
                rect.localScale = Vector3.one;
            }
        );

        m_jobCloseButton.onClick.AddListener(() =>
            {
                jobFader.FadeIn();
                panelFader.FadeOut();
            }
        );
    }

    IEnumerator Start()
    {
        yield return new WaitUntil(() => GameManager.s_Instance.GetDataLoaded());
        EventStallData eventStallData = GameManager.s_Instance.GetEventData(StallIndex);
        if (eventStallData != null)
        {
            if (m_CompanyNameText != null) m_CompanyNameText.text = eventStallData.CompanyName;
            if (m_DescriptionText != null) m_DescriptionText.text = eventStallData.Description;
            if (m_SqaureLogoMaterial != null)
            {
                LogoSquare = eventStallData.LogoRectangle;
                LoadMaterialImage(m_SqaureLogoMaterial, LogoSquare);
            }

            if (m_RectangleLogoMaterial != null)
            {
                LogoRectangle = eventStallData.LogoRectangle;
                LoadMaterialImage(m_RectangleLogoMaterial, LogoRectangle);
            }

            SetLinks(eventStallData.VideoURL, eventStallData.DocumentURL, eventStallData.VideoThumbnailURL,
                eventStallData.DocumentThumbnailURL,eventStallData.socialLinks);

            if (m_listingJobs.Length > 0)
            {
                for (int i = 0; i < eventStallData.m_Jobs.Count; i++)
                {
                    int tindex = i;
                    SetJobsData(eventStallData.m_Jobs[i].jobid,eventStallData.m_Jobs[i].jobname, eventStallData.m_Jobs[i].description,
                        eventStallData.m_Jobs[i].experience, eventStallData.m_Jobs[i].joblink,eventStallData.m_Jobs[i].location,eventStallData.m_Jobs[i].salary,eventStallData.m_Jobs[i].noticePeriod);
                    m_listingJobs[i].gameObject.SetActive(true);
                    m_listingJobs[i].GetComponentInChildren<Text>().text = eventStallData.m_Jobs[i].jobname;
                    m_listingJobs[i].GetComponent<Button>().onClick.AddListener(() => { OpenJobDescription(tindex); });
                }
            }
        }
    }

    private void YouTubeButton()
    {
        Application.OpenURL(YoutubeLink);
    }

    private void PDFButton()
    {
        Application.OpenURL(BrochureLink);
    }

    private void FaceBookButton() { Application.OpenURL(facebookLink); }
    private void InstagramButton() { Application.OpenURL(instagramLink); }
    private void LinkedinButton() { Application.OpenURL(linkedinLink); }
    private void XButton() { Application.OpenURL(Xlink); }

    public void OpenJobDescription(int i)
    {
        Debug.Log($"TEST {i}");
        int[] appliedJobIds = GameManager.s_Instance.GetJobApplications().data.applied_job_ids;
        bool alreadyApplied = System.Array.Exists(appliedJobIds, id => id == m_eventJobs[i].id);
        if (alreadyApplied)
        {
            jobFader.FadeIn();
            JobAlreadyAppliedFader.FadeOut();
            return;
        }
        jobDescriptionFader.FadeOut();
        jobFader.FadeIn();
        m_jobDisplay.SetJobData(m_eventJobs[i].name, m_eventJobs[i].description, m_eventJobs[i].experience,
            m_eventJobs[i].jobLink,m_eventJobs[i].location,m_eventJobs[i].salary,m_eventJobs[i].noticePeriod);
    }

    public void SetLinks(string youtubeLink, string brochureLink, string youtubeThumbnailLink,
        string brochureThumbnailLink,SocialLinksData socialLinks)
    {
        YoutubeLink = youtubeLink;
        BrochureLink = brochureLink;
        YoutubeThumbnailLink = youtubeThumbnailLink;
        BrochureThumbnailLink = brochureThumbnailLink;
        facebookLink = socialLinks.facebook;
        instagramLink = socialLinks.instagram;
        linkedinLink = socialLinks.linkedin;
        Xlink = socialLinks.x;
        if (m_PlayButtonThumbnail != null && m_PDFButtonThumbnail != null)
        {
            LoadImage(m_PlayButtonThumbnail, YoutubeThumbnailLink);
            LoadImage(m_PDFButtonThumbnail, BrochureThumbnailLink);
        }
    }

    public void SetJobsData(int id, string jobname, string jobDescription, string jobExperience, string link,string location,string salary,string noticePeriod)
    {
        EventJobsData jobdata = new EventJobsData();
        jobdata.id = id;
        jobdata.name = jobname;
        jobdata.description = jobDescription;
        jobdata.experience = jobExperience;
        jobdata.jobLink = link;
        jobdata.location = location;
        jobdata.salary = salary;
        jobdata.noticePeriod = noticePeriod;
        m_eventJobs.Add(jobdata);
    }

    private void LoadImage(RawImage img, string url)
    {
        StartCoroutine(LoadImageCoroutine(img, url));
    }

    private IEnumerator LoadImageCoroutine(RawImage img, string url)
    {
        using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(url))
        {
            yield return request.SendWebRequest();
            if (request.result == UnityWebRequest.Result.Success)
            {
                Texture2D texture = DownloadHandlerTexture.GetContent(request);
                img.texture = texture;
            }
            else
            {
                Debug.LogError($"Failed to load image from {url}: {request.error}");
            }
        }
    }

    private void LoadMaterialImage(Material mat, string url)
    {
        StartCoroutine(LoadMaterialImageCoroutine(mat, url));
    }

    private IEnumerator LoadMaterialImageCoroutine(Material mat, string url)
    {
        using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(url))
        {
            yield return request.SendWebRequest();
            if (request.result == UnityWebRequest.Result.Success)
            {
                Texture2D texture = DownloadHandlerTexture.GetContent(request);
                mat.mainTexture = texture;
            }
            else
            {
                Debug.LogError($"Failed to load image from {url}: {request.error}");
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        m_EntryEvent.Invoke();
    }

    private void OnTriggerStay(Collider other)
    {
        float distance = Vector3.Distance(other.transform.position, gameObject.transform.position);
        if (distance < Threshold)
        {
            m_btnAnim.ExpandButton();
        }
        else
        {
            m_btnAnim.ShrinkButton();
        }

        if (Input.GetKeyDown(KeyCode.F))
        {
            m_ButtonEvent.Invoke();
        }
    }

    private void OnTriggerExit(Collider other)
    {
        m_ExitEvent.Invoke();
    }
}

[Serializable]
public class EventJobsData
{
    public int id;
    public string name;
    public string description;
    public string experience;
    public string location;
    public string noticePeriod;
    public string salary;
    public string jobLink;
}