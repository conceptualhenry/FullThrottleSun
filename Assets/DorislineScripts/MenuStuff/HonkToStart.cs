using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class HonkToStart : MonoBehaviour, IPointerClickHandler
{
    public UnityEvent onClick;
    public GameObject ControlScreen;
    public GameObject MenuScreen;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        onClick.Invoke();
    }

    public void OnTriggerEnter(Collider other)
    {
        print("entered entered");
        StartCoroutine(waitMenu());
    }

    public void StartGame()
    {
        SceneManager.LoadScene("0_Build");
        //SceneManager.LoadScene("_FinalWinterBuild");
    }

    public void ControlScene()
    {
        MenuScreen.SetActive(false);
        ControlScreen.SetActive(true);
    }

    public void BackToMain()
    {
        MenuScreen.SetActive(true);
        ControlScreen.SetActive(false);
    }

    IEnumerator waitMenu()
    {
        yield return new WaitForSeconds(10);
        StartGame();
    }
}
