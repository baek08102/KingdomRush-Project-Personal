using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 건설 지점 버튼의 Sprite Swap, 건설 메뉴 표시, 타워 선택을 담당한다.
public class BuildPointUI : MonoBehaviour
{
    [Header("건설 지점")]
    [SerializeField] private TowerBuildSpot towerBuildSpot;
    [SerializeField] private Button buildPointButton;
    [SerializeField] private GameObject buildRing;

    [Header("타워 건설 버튼 4개")]
    [SerializeField] private Button archerButton;
    [SerializeField] private Button barracksButton;
    [SerializeField] private Button mageButton;
    [SerializeField] private Button cannonButton;

    private void Reset()
    {
        towerBuildSpot = GetComponent<TowerBuildSpot>();
    }

    private void OnValidate()
    {
        if (towerBuildSpot == null)
        {
            towerBuildSpot = GetComponent<TowerBuildSpot>();
        }
    }

    private void Awake()
    {
        if (towerBuildSpot == null)
        {
            towerBuildSpot = GetComponent<TowerBuildSpot>();
        }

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
            archerButton.onClick.AddListener(() => OnSelectTower(TowerType.Arrow));
        }

        if (barracksButton != null)
        {
            barracksButton.onClick.AddListener(() => OnSelectTower(TowerType.Barracks));
        }

        if (mageButton != null)
        {
            mageButton.onClick.AddListener(() => OnSelectTower(TowerType.Magic));
        }

        if (cannonButton != null)
        {
            cannonButton.onClick.AddListener(() => OnSelectTower(TowerType.Bomb));
        }
    }

    private void Start()
    {
        RefreshBuildPointButton();
    }

    private void Update()
    {
        // 건설 중이거나 이미 타워가 있다면 버튼 이미지를 숨긴다.
        // 타워가 파괴되면 버튼을 다시 표시한다.
        RefreshBuildPointButton();

        if (buildRing == null || !buildRing.activeSelf)
        {
            return;
        }

        if (Input.GetMouseButtonDown(0) && !IsPointerOverRingOrPoint())
        {
            CloseRing();
        }
    }

    private void RefreshBuildPointButton()
    {
        if (buildPointButton == null || towerBuildSpot == null)
        {
            return;
        }

        bool canBuild = towerBuildSpot.CanBuild;

        if (buildPointButton.interactable != canBuild)
        {
            buildPointButton.interactable = canBuild;
        }

        // 별도 Image를 만들지 않고 Button의 기존 Target Graphic을 사용한다.
        Graphic graphic = buildPointButton.targetGraphic;
        if (graphic != null && graphic.enabled != canBuild)
        {
            graphic.enabled = canBuild;
        }

        if (!canBuild && buildRing != null && buildRing.activeSelf)
        {
            CloseRing();
        }
    }

    private bool IsPointerOverRingOrPoint()
    {
        if (EventSystem.current == null)
        {
            return false;
        }

        PointerEventData eventData = new PointerEventData(EventSystem.current)
        {
            position = Input.mousePosition
        };

        List<RaycastResult> results = new List<RaycastResult>();
        EventSystem.current.RaycastAll(eventData, results);

        foreach (RaycastResult result in results)
        {
            GameObject hit = result.gameObject;

            if (hit == gameObject ||
                (buildPointButton != null && hit == buildPointButton.gameObject))
            {
                return true;
            }

            if (buildRing != null &&
                (hit == buildRing || hit.transform.IsChildOf(buildRing.transform)))
            {
                return true;
            }
        }

        return false;
    }

    public void ToggleRing()
    {
        if (buildRing == null || towerBuildSpot == null || !towerBuildSpot.CanBuild)
        {
            return;
        }

        buildRing.SetActive(!buildRing.activeSelf);
    }

    public void CloseRing()
    {
        if (buildRing != null)
        {
            buildRing.SetActive(false);
        }
    }

    private void OnSelectTower(TowerType towerType)
    {
        if (towerBuildSpot == null)
        {
            Debug.LogWarning("[BuildPointUI] TowerBuildSpot 참조가 없습니다.", this);
            CloseRing();
            return;
        }

        towerBuildSpot.BuildTower(towerType);
        Debug.Log($"선택한 타워: {towerType}", this);
        CloseRing();
        RefreshBuildPointButton();
    }
}
