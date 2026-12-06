using System;
using System.Collections;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Networking;
public class GameManager : MonoBehaviour
{
    [SerializeField] JobApplicationsResponse m_JobApplicationsResponse;
    [SerializeField] VirtualEventSession.LoginResponse m_LoginResponse;
    [SerializeField] List<Stall> m_Stalls;
    [SerializeField] private List<WebinarExtractedData> m_WebinarExtractedData;
    [SerializeField] List<EventStallData> m_Events;
    [SerializeField] bool IsDataLoaded = false;
    [SerializeField] bool IsStallsDataLoaded = false;
    
    private string ApiUrl = "https://aisling.virtualevents.my/api/v1/virtual-environment/me/applications";
    private const string ApiKey = "vbe_YwBDr0Jmu8JjBFwFRCVEoI3rSZpPchNekS9LiM4Wdg9OtiXE";
    
    public static GameManager s_Instance;
    private void Awake()
    {
        if(s_Instance == null)
        {
            s_Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
        
    }

    private void Start()
    {
        SceneFader fader = FindFirstObjectByType<SceneFader>();
        if (fader != null)
        {
            fader.FadeImmidietely();
            
        }
    }

    public void SetLoginResponse(VirtualEventSession.LoginData data)
    {
        m_LoginResponse.data = data;
        GetAppliedJobs();
    }

    public void GetAppliedJobs()
    {
        StartCoroutine(GetUserAppliedJobs(ApiUrl, m_LoginResponse.data.token));
    }

    IEnumerator GetUserAppliedJobs(string url, string token)
    {
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.SetRequestHeader("x-api-key", ApiKey);
            request.SetRequestHeader("Authorization", "Bearer " + token);
            request.SetRequestHeader("Accept", "application/json");

            yield return request.SendWebRequest();

            Debug.Log("Status Code: " + request.responseCode);
            Debug.Log("Response: " + request.downloadHandler.text);

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("Request failed: " + request.error);
                yield break;
            }
            else
            {
                m_JobApplicationsResponse = JsonUtility.FromJson<JobApplicationsResponse>(request.downloadHandler.text);
            }

            // Parse the JSON response here if needed.
        }
    }

    public JobApplicationsResponse GetJobApplications()
    {
        return m_JobApplicationsResponse;
    }
    public string GetUserTokken()
    {
        return m_LoginResponse.data.token;
    }

    public void SetEventData(string companyName, string description, string docUrl, string videoUrl, string docThumbnaiUrl, string videoThumbnailUrl,SocialLinksData socials,string logoSquare,string logoRectangle,Job[] jobs)
    {
        EventStallData eventData = new EventStallData
        {
            CompanyName = companyName,
            Description = description,
            DocumentURL = docUrl,
            VideoURL = videoUrl,
            DocumentThumbnailURL = docThumbnaiUrl,
            VideoThumbnailURL = videoThumbnailUrl,
            LogoSquare = logoSquare,
            LogoRectangle = logoRectangle,
            socialLinks = socials
        };
        
        eventData.SetJobs(jobs);

        m_Events.Add(eventData);
    }

    public EventStallData GetEventData(int index)
    {
        Debug.Log($"Event data count: {m_Events.Count}, requested index: {index}");
        if (m_Events.Count >= 0 && index < m_Events.Count)
        {
            return m_Events[index];
        }
        else
        {
            Debug.LogWarning("No event data available.");
            return null;
        }
    }

    public void SetDataLoaded(bool isLoaded)
    {
        IsDataLoaded = isLoaded;
    }
    public bool GetDataLoaded()
    {
        return IsDataLoaded;
    }

    public bool GetStallsDataLoaded()
    {
        return IsStallsDataLoaded;
    }

    public List<Stall> GetStalls()
    {
        return m_Stalls;
    }

    public void SetStallData(string stallName, bool active,string logo)
    {
        Stall l_stall = new Stall();
        l_stall.m_StallData = new StallData
        {
            m_stallName = stallName,
            IsActive = active,
            m_LogoRectangle = logo
            
        };
        
        m_Stalls.Add(l_stall);
    }

    public void SetWebinaData(string webinaName, string webinaUrl, string time, Speaker[] speakers )
    {
        WebinarExtractedData webinarExtractedData = new WebinarExtractedData();
        webinarExtractedData.m_WebinarName = webinaName;
        webinarExtractedData.m_WebinarUrl = webinaUrl;
        webinarExtractedData.m_time = time;
        webinarExtractedData.Speakers = speakers;
        m_WebinarExtractedData.Add(webinarExtractedData);
    }

    public WebinarExtractedData GetWebinarExtractedData(int index)
    {
        if(index < m_WebinarExtractedData.Count)  return m_WebinarExtractedData[index];
        return null;
    }
    
    public void LoadScene(int sceneIndex)
    {
        SceneManager.LoadSceneAsync(sceneIndex);
    }
}

[Serializable]
public class Stall
{
    public StallData m_StallData;
}

[Serializable]
public class StallData
{
    public string m_stallName;
    public bool IsActive;
    public string m_LogoRectangle;
}

[Serializable]
public class EventStallData
{
    public string CompanyName;
    public string Description;
    public string DocumentURL;
    public string VideoURL;

    public string DocumentThumbnailURL;
    public string VideoThumbnailURL;

    public string LogoSquare;
    public string LogoRectangle;
    public SocialLinksData socialLinks;
    public List<EventStallJobs> m_Jobs = new List<EventStallJobs>();

    public void SetJobs(Job[] jobs)
    {
        for (int i = 0; i < jobs.Length; i++)
        {
            EventStallJobs l_stalljobs = new EventStallJobs
            {
                jobid = jobs[i].id,
                jobname = jobs[i].title,
                description = jobs[i].short_description,
                experience = jobs[i].experience,
                joblink = jobs[i].api_apply_url,
                location = jobs[i].location,
                salary = jobs[i].salary_range,
                noticePeriod = "45 Days"
            };
            m_Jobs.Add(l_stalljobs);
        }
    }
}

[Serializable]
public class EventStallJobs
{
    public int jobid;
    public string jobname;
    public string description;
    public string experience;
    public string location;
    public string salary;
    public string noticePeriod;
    public string joblink;
}

[Serializable]
public class WebinarExtractedData
{
    public string m_WebinarName;
    public string m_WebinarUrl;
    public string m_time;
    public Speaker[] Speakers;
}


// APPLIED JOB APPLICATION

[Serializable]
public class JobApplicationsResponse
{
    public JobApplicationsData data;
}

[Serializable]
public class JobApplicationsData
{
    public JobApplication[] applications;
    public int application_count;
    public int[] applied_job_ids;
}

[Serializable]
public class JobApplication
{
    public int id;
    public string status;
    public string status_label;
    public string applied_at;

    public AppliedJob job;
    public ApplicationBooth booth;
}

[Serializable]
public class AppliedJob
{
    public int id;
    public string title;
}

[Serializable]
public class ApplicationBooth
{
    public int id;
    public string name;
}