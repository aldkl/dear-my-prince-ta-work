# Project-S — 이창준(aldkl) 기여분 추출본

팀 프로젝트 **[CK-MnMs/Project-S](https://github.com/CK-MnMs/Project-S)** (Unity URP, 프로젝트명 *Dear My Prince*)에서
**제가 작성한 커밋과 제가 수정한 파일만** 뽑아낸 포트폴리오용 저장소입니다.

> ⚠️ **이 저장소는 실행되지 않습니다.** 팀원이 작성한 코드·에셋과 서드파티 에셋이 모두 빠져 있어
> Unity에서 열어도 컴파일되지 않습니다. **작업 이력과 결과물 열람 전용**입니다.
> 플레이 가능한 전체 프로젝트는 원본 저장소를 참고하세요.

---

## 요약

| 항목 | 값 |
|---|---|
| 커밋 수 | **482** (본인 476 + 브랜치 연결용 빈 머지 커밋 6) |
| 기간 | 2025-03-23 ~ 2025-12-06 (약 9개월) |
| 브랜치 | 28개 (원본의 브랜치 구조 유지) |
| 파일 수 (`main`) | 2,698개 / 약 744 MB |
| 담당 | Unity Technical Artist |

### 월별 커밋

```
2025-03  ███ 7
2025-04  ████████████████████████████████████████████ 106
2025-05  ██████████████████████████████ 73
2025-06  ██████████████████████ 54
2025-07  █ 1
2025-08  █████ 12
2025-09  █████████████████ 41
2025-10  ███████████████████████████████ 75
2025-11  ██████████████████████████████████████████████ 111
2025-12  █ 2
```

---

## 주요 작업

### 셰이더 / 렌더링 — `Assets/Arts/Shader/`

URP 기반 툰 셰이더 파이프라인을 직접 구축했습니다.

- **`SrokaURPToon` / `SrokaURPToonAlpha` / `SrokaURPEntityToon`** — 캐릭터·엔티티·알파용 툰 셰이더 3종
- **`ShaderLibrary/Sroka*.hlsl`** (7종) — 아웃라인 유틸, 공통 이펙트, 엔티티 라이팅, 알파 처리 등 공용 HLSL 라이브러리
- **`SrokaToonShaderGUI.cs` / `SrokaEntityShaderGUI.cs`** — 셰이더 전용 커스텀 머티리얼 인스펙터
- **`MnMs_ToonShader.shader`** — 팀 공용 툰 셰이더
- **Shader Graph** — 물(`Water`)·폭포(`Sroka_WaterFall`)·코스틱 데칼(`WaterCausticsDecal`),
  나뭇잎 바람(`WavingLeavesURP` / `FarWavingLeavesURP`), 몬스터 림라이트(`MonsterLim`)
- **`FakeShadow/`** — 렌더 텍스처 기반 구름·숲 그림자
- **`RandomizedTileShader` / `SrokaShuffledTexturesShader`** — 타일링 반복 제거

셰이더 관련 파일은 `.shader` / `.hlsl` / `.shadergraph` 합계 32개입니다.

> 툰 셰이더의 `Nilo*.hlsl`, `SimpleURPToonLitOutlineExample_*.hlsl` 은
> [ColinLeung-NiloCat/UnityURPToonLitShaderExample](https://github.com/ColinLeung-NiloCat/UnityURPToonLitShaderExample) (MIT)
> 을 기반으로 하며, `Sroka*` 파일이 이를 확장한 자체 구현입니다.

### 에디터 툴 — `Assets/Scripts/AnimationTools/`

애니메이션에 이펙트를 붙이고 미리보기하는 **Animation Effect Editor** 를 제작했습니다.
타임라인 렌더러, 파티클 프리뷰, 클립 선택기, 모델 로더 등 53개 스크립트로 구성됩니다.
그 외 피직스 머티리얼 일괄 설정 윈도우 등 팀 워크플로 자동화 툴을 만들었습니다.

### 환경 아트 / 씬 — `Assets/Arts/`, `Assets/Scenes/`

머티리얼 486개, 프리팹 153개, FBX 144개, 애니메이션 80개, 씬 17개.
배경 오브젝트·지형·수면·폭포·안개 등 스테이지 룩 개발과 씬 세팅을 담당했습니다.

---

## 어떻게 만들어졌나

[git-filter-repo](https://github.com/newren/git-filter-repo) 로 원본 저장소를 필터링했습니다.

```bash
git clone --mirror https://github.com/CK-MnMs/Project-S.git
cd Project-S.git
git filter-repo \
  --invert-paths --paths-from-file exclude-paths.txt \
  --mailmap mailmap.txt \
  --commit-callback "if b'wns0134' not in commit.author_email: commit.file_changes = []" \
  --prune-empty always --prune-degenerate always
```

- 제 이메일(`wns0134@naver.com`, `wns0134@gmail.com`)이 아닌 커밋은 변경 내역을 비우고 제거했습니다.
  결과적으로 **제 커밋이 건드린 파일만** 트리에 남습니다.
- 커밋 작성자명이 `aldkl` / `Sroka` / `changjunCCRC` 로 흩어져 있어 `aldkl` 로 통일했습니다(이메일은 원본 유지).
- 아래 서드파티·빌드 산출물은 라이선스와 용량 문제로 제외했습니다.

<details>
<summary>제외 경로 목록</summary>

```
Assets/Plugins/                          # Polyart, MagicaCloth2, TextMesh Pro, FMOD 등
Assets/Polyart/
Assets/MagicaCloth2/
Assets/Samples/                          # Unity 패키지 샘플
Assets/Stylize Tree &Grasses samples/
Assets/ProtoType/lilToon/
Assets/Prefab Brush/
Assets/Customizable Stylized Lava Shader/
Assets/Wingman/
Assets/FMODBanks/                        # FMOD 빌드 산출물
Packages/dev.ameye.linework-lite/
Packages/Lib.Harmony.2.3.6/
FMODAsset/*/. cache, Build, .unsaved     # FMOD 캐시·빌드
.idea/
```
</details>

### 알려진 한계

- **파일 히스토리에 구멍이 있습니다.** 팀원이 같은 파일을 수정한 커밋은 빠져 있어,
  `git log <파일>` 이 원본과 다르게 보입니다.
- **팀원이 삭제한 파일이 남아 있습니다.** 제가 추가한 뒤 다른 사람이 지운 파일은
  삭제 커밋이 제거되면서 트리에 그대로 남습니다.
- **머지 커밋 6개**는 제 브랜치들을 잇기 위해 남긴 구조적 커밋으로, 변경 내역은 비어 있습니다.

---

## 라이선스

원본과 동일하게 **MIT License** 를 따릅니다. 저작권 표기는 원 저작권자인 CK-MnMs 팀에 있습니다.
자세한 내용은 [LICENSE](./LICENSE) 를 확인하세요.
