# 삽질부자 — 땅 파서 부자 되기 (게임 알고리즘 기말 모작)

원작 참고: Bills Must Be Paid 류 클리커·인크리멘탈 · Unity 6000.3.23f1 · 3D(고정 카메라) · Windows

## 실행 방법
1. Unity에서 프로젝트를 엽니다. (스크립트 컴파일에 잠깐 걸려요)
2. 위쪽 메뉴 **삽질부자 → 1. 게임 씬 만들기** 를 누릅니다.
3. ▶ Play → 시작하기
4. 빌드: 메뉴 **삽질부자 → 2. 윈도우 빌드** → 프로젝트 폴더의 `Builds/DigRich/DigRich.exe`

## 조작
- 블록 클릭: 맨 위 블록 파기 (땅은 위에서부터만 팔 수 있음 = Stack)
- 마우스 휠 / W·S: 위아래 보기
- 다이너마이트 모드에서 클릭: 그 열 폭파 (Esc 취소)

## 게임 규칙
- 흙·돌 → 바로 돈 / 광석 → 광차(Queue)로 창고 / 보석 → 보석함(8칸) / TNT → 연쇄 폭발
- 창고 광석은 팔거나, 곡괭이 제작 재료로 씀
- 고지서가 45초마다 도착, 75초 안에 납부. 3번 연체하면 파산
- 땅 대출 300,000원을 갚으면 승리 엔딩

## 폴더
| 폴더 | 내용 |
| --- | --- |
| Scripts/Algorithms | 교수님 강의 알고리즘을 옮긴 순수 C# 클래스 (MonoBehaviour 아님) |
| Scripts/Game | 게임 진행(DigRichGame), 3D 화면(World), UI, 일꾼, 효과 |
| Resources | 블록 셰이더, 한글 글꼴(Noto Sans KR, OFL) |
| Editor | 메뉴로 씬 만들기 · 윈도우 빌드 |

## 강의 알고리즘 ↔ 코드
| 강의 | 교수님 코드 | 삽질부자 코드 | 게임에서 하는 일 |
| --- | --- | --- | --- |
| 2강 Stack | WarehouseData (Stack) | `MineColumn` | 땅 한 줄 = 스택. Peek로 맨 위 확인, Pop으로 한 칸 파기 |
| 2강 Queue | WarehouseData (Queue) | `OreCart`, `oreLoadTimes` | 광차 대기열(FIFO), 최근 30초 채굴 기록 |
| 3강 Dictionary·Hash | ProductCatalog | `OreCatalog`, 창고 `warehouse`, 재질 캐시 | 광물 도감 ID→정보, 이름→ID, 창고 개수 |
| 4강 Queue & Graph | PandemicInfectionAlgorithm | `ChainExplosion` | TNT 연쇄 폭발: 이웃 열 그래프 + 폭발 큐 + 중복 방지 HashSet |
| 4·6·8강 BFS | BfsRescuePathfinder | `BfsMinePathfinder` | 일꾼이 판 굴만 따라 목표 블록까지 최단 경로 |
| 7강 백트래킹 · 9강 족보 | BestHandAdvisor, PokerHandEvaluator | `GemBestSetAdvisor`, `GemSetEvaluator` | 보석함 1~5개 조합 전체 탐색 → 최고가 세트 판매 |
| 10강 시너지 | SynergyCalculator | `CrewSynergyCalculator` | 일꾼 종족·직업 수 집계 → 채굴력·이동·광차·월급 보너스 |
| 10강 타겟 선택 | TargetSelector | `WorkerTargetSelector` | 맡은 사람 없음 → 가치 → 거리 → 단단함 → ID 순 선형 탐색 |
| 11강 생산 계획 | ProductionPlanner | `SmeltingPlanner` | 곡괭이 제작법 DFS 후위 순회 → 제작 순서, 필요 광석 수 |
| 11강 병목 | BottleneckAnalyzer | `BottleneckAnalyzer` | 채굴 vs 광차 분당 처리량 비교 → 느린 공정 표시 |
| 11강 주문 스케줄러 | OrderScheduler | `BillScheduler` | 고지서 중 우선순위 → 마감 → 금액 → ID 순으로 다음 납부 대상 선택 |
