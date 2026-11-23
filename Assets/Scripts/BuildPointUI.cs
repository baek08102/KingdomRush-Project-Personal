using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class BuildPointUI : MonoBehaviour
{
    [SerializeField] private Button buildPointButton;
    [SerializeField] private GameObject buildRing;

    [Header("타워 건설 버튼 4개")]
    [SerializeField] private Button archerButton;
    [SerializeField] private Button barracksButton;
    [SerializeField] private Button mageButton;
    [SerializeField] private Button cannonButton;

    private void Awake()
    {
        if (buildRing != null)
        {
            buildRing.SetActive(false);
        }

        if (buildPointButton != null)
        {
            buildPointButton.onClick.AddListener(ToggleRing);
        }

        if (archerButton != null)
        {
            archerButton.onClick.AddListener(() => OnSelectTower("Archer"));
        }

        if (barracksButton != null)
        {
            barracksButton.onClick.AddListener(() => OnSelectTower("Barracks"));
        }

        if (mageButton != null)
        {
            mageButton.onClick.AddListener(() => OnSelectTower("Mage"));
        }

        if (cannonButton != null)
        {
            cannonButton.onClick.AddListener(() => OnSelectTower("Cannon"));
        }
    }

    private void Update()
    {
        if (buildRing == null || !buildRing.activeSelf) return;

        if (Input.GetMouseButtonDown(0) && !IsPointerOverRingOrPoint())
        {
            CloseRing();
        }
    }

    private bool IsPointerOverRingOrPoint()
    {
        if (EventSystem.current == null) return false;

        PointerEventData eventData = new PointerEventData(EventSystem.current)
        {
            position = Input.mousePosition
        };

        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        foreach (RaycastResult result in results)
        {
            GameObject hit = result.gameObject;

            if (hit == gameObject || (buildPointButton != null && hit == buildPointButton.gameObject))
            {
                return true;
            }

            if (buildRing != null && (hit == buildRing || hit.transform.IsChildOf(buildRing.transform)))
            {
                return true;
            }
        }

        return false;
    }

    public void ToggleRing()
    {
        if (buildRing == null) return;
        buildRing.SetActive(!buildRing.activeSelf);
    }

    public void CloseRing()
    {
        if (buildRing != null)
        {
            buildRing.SetActive(false);
        }
    }

    private void OnSelectTower(string towerType)
    {
        Debug.Log($"선택한 타워: {towerType}");
        CloseRing();
    }
}