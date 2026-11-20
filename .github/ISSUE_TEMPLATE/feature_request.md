---
name: Feature request
about: Suggest an idea for this project
title: ''
labels: ''
assignees: ''

---

name: 기능 추가
description: 구현할 기능과 기대 동작, 작업 범위, 완료 기준을 정리합니다.
title: "[Feature]: "
body:
  - type: textarea
    id: overview
    attributes:
      label: 기능 개요
      description: 어떤 기능을 추가하고 왜 필요한지 적어주세요.
      placeholder: 예시) 플레이어가 빈 기단을 클릭해 타워를 배치할 수 있게 합니다.
    validations:
      required: true
  - type: textarea
    id: expected-behavior
    attributes:
      label: 기대 동작
      description: 어떤 조건에서 어떤 조작을 하면 어떤 결과가 나와야 하는지 적어주세요.
      placeholder: |
        골드가 충분할 때 빈 기단을 클릭하면 타워가 생성되고 골드가 차감됩니다.
        골드가 부족하면 타워가 생성되지 않고 안내가 표시됩니다.
    validations:
      required: true
  - type: textarea
    id: scope
    attributes:
      label: 구현 범위
      description: 작업을 확인할 수 있는 단위로 나눠 적어주세요.
      placeholder: |
        - [ ] 기단 클릭 처리
        - [ ] 타워 생성과 골드 차감
    validations:
      required: true
  - type: textarea
    id: acceptance-criteria
    attributes:
      label: 완료 기준 및 검증
      description: 완료 여부를 판단할 수 있는 결과와 확인 방법을 적어주세요.
      placeholder: |
        - [ ] Unity Play Mode에서 골드가 충분할 때 타워가 생성되고 골드가 한 번만 차감되는지 확인합니다.
        - [ ] 골드가 부족할 때 타워가 생성되지 않는지 확인합니다.
    validations:
      required: true
  - type: textarea
    id: references
    attributes:
      label: 관련 자료
      description: 관련 이슈 번호, 기획 문서, 에셋 링크가 있다면 적어주세요.
    validations:
      required: false
  - type: upload
    id: attachments
    attributes:
      label: 참고 이미지
      description: 화면 스케치나 스크린샷이 있다면 첨부해 주세요.
    validations:
      required: false
