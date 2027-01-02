# AI 레어도

[한국어](README.ko.md) | [English](README.md) | [简体中文](README.zh.md)

AI가 자주 고르는 카드일수록 레어도가 높아 보이게 바꾸는 모드입니다. 같은 카드도 막이 바뀌면 등급이 달라집니다. 유물에도 등급 색 테두리가 생깁니다. 일러스트는 바꾸지 않아서 쓰던 일러스트 모드와 함께 쓸 수 있습니다.

**[창작마당에서 구독하기](https://steamcommunity.com/sharedfiles/filedetails/?id=3867713608)**

![적용 전, AI 선택률, 적용 후](workshop/previews/02-compare.jpg)

## 막별 등급

![막이 바뀔 때마다 등급이 달라지는 카드](docs/acts-kor.gif)

AI는 막마다 다른 카드를 고릅니다. 기사회생은 1막 4%에서 3막 52%로 오르고, 무자비는 77%에서 21%로 떨어집니다. 다음 막으로 넘어가면 카드 모습도 그 막의 등급에 맞춰 바뀝니다. 캐릭터 카드 480장 중 282장이 막에 따라 등급이 다릅니다.

## 카드 강화

![강화로 S가 되는 카드](docs/upgrade.gif)

강화해서 S가 되는 카드는 그 순간 틀이 사라지고 일러스트가 카드를 채웁니다. 2막에서 악마의 형상은 A에서 S로, 버퍼는 B에서 S로 오릅니다. 모닥불에서 카드를 고르면 강화 전후 모습을 나란히 볼 수 있습니다.

![모닥불 강화 화면](docs/smith.gif)

## 만든 이유

승천 10 승률이 92%인 AI는 사람과 다른 카드를 고릅니다. 돌 갑옷을 고른 비율은 플레이어가 19%, AI가 81%입니다. 정밀은 반대로 플레이어가 37%, AI가 1%입니다.

AI가 어떤 카드를 높게 치는지 궁금해도, 카드를 고를 때마다 통계를 찾아보기는 번거롭습니다. 그래서 AI의 선택률을 레어도처럼 카드에 입혔습니다.

## 등급표

![S부터 F까지 카드 모습](docs/tiers.jpg)

| 등급 | AI 선택률 | 카드 모습 |
| --- | --- | --- |
| S | 70% 이상 | 틀 없는 전체 일러스트, 무지개 광택 |
| A | 50% 이상 | 금색 이름, 금빛 광택 |
| B | 30% 이상 | 보라색 이름, 옅은 광택 |
| C | 15% 이상 | 원래 모습 |
| D | 5% 이상 | 누렇게 바랜 색 |
| F | 5% 미만 | 흑백, 해진 가장자리 |

보상, 상점, 덱, 손패, 도감에 모두 적용됩니다.

## 일러스트 모드 호환

다른 모드로 일러스트를 바꿨다면 바뀐 그림에 효과가 들어갑니다. 이 페이지의 스크린샷은 모두 기본 일러스트로 찍었습니다. 다른 모드가 이미 전체 일러스트로 만든 카드는 그 배치를 그대로 둡니다.

같이 켜서 확인한 모드: [Skin Changer](https://steamcommunity.com/sharedfiles/filedetails/?id=3787302680), [SilentCardAnimerRework](https://steamcommunity.com/sharedfiles/filedetails/?id=3747583717), [IroncladFemPortraits](https://steamcommunity.com/sharedfiles/filedetails/?id=3779055290), [RegentFemPortraits](https://steamcommunity.com/sharedfiles/filedetails/?id=3747751411), [NecrobinderCardPortraits](https://steamcommunity.com/sharedfiles/filedetails/?id=3749627968), [Mechaneko Defect card art](https://steamcommunity.com/sharedfiles/filedetails/?id=3857096269)

## S 카드 그림 위치 조정

![그림 위치 조정 화면](docs/adjust-kor.gif)

S 카드는 일러스트 가운데를 카드 크기에 맞춰 보여 줍니다. 인물이 잘리면 카드를 크게 보는 화면에서 "그림 위치 조정"을 누르세요. 끌어서 옮기고 휠이나 막대로 2배까지 확대할 수 있습니다. 위치는 카드마다 저장되고 "원래대로"를 누르면 지워집니다.

## 등급 기준

![강화 전후 등급](docs/upgrade-tiers.jpg)

- 사용한 AI: [SpireNet v2.2](https://github.com/YuuLuo/spirenet) (제작 YuuLuo)
- 기록: 승천 10, 캐릭터당 1,000판. [AI Decision Tutor](https://github.com/zyf072/Spire2_AIAdvisor)(제작 zyf072)에 실린 통계
- 선택률: 카드 보상에 나온 횟수 중 AI가 고른 비율
- 막: 1막, 2막, 3막의 선택률을 따로 계산. 런 밖의 도감에는 전체 선택률로 표시
- 강화: 플레이어가 모닥불에서 먼저 강화하는 카드는 강화하면 등급이 1~2단계 상승
- 무색 카드: 다른 AI인 [AlphaDefect](https://github.com/hmty-CHEN/AlphaDefect-Public)(제작 hmty-CHEN)의 선택률

플레이어 수치는 [Spire Codex](https://spire-codex.com)의 승천 10 통계입니다.

## 유물

![유물 등급 색](workshop/previews/05-relics.jpg)

AI는 나온 유물을 거의 다 가져가서 선택률로 등급을 나눌 수 없습니다. 그래서 대부분의 유물은 Spire Codex의 플레이어 통계를 따릅니다. 고대 유물은 여러 개 중 하나를 고르므로 AlphaDefect의 선택률을 씁니다. 내 캐릭터의 기록이 부족한 유물은 다른 캐릭터의 등급을 씁니다. D 유물은 누렇게 바래고 F 유물은 흑백이 됩니다. 시작 유물에는 등급이 없습니다.

## 설정

![설정 화면](docs/settings-kor.jpg)

게임 설정의 Mod Configuration (BaseLib)에서 바꿉니다. 카드와 유물 표시를 따로 끌 수 있고 전체 일러스트, 광택, 빛바램, 움직임도 하나씩 끌 수 있습니다. 설정 화면은 한국어, 영어, 중국어(간체)를 지원합니다.

## 참고

- 등급은 여러 판의 평균입니다. 지금 덱에 맞는 카드를 추천하지는 않습니다.
- 다른 모드가 추가한 카드와 기록이 50번 미만인 카드는 원래 모습으로 나옵니다.
- 겉모습만 바꾸며 카드 수치와 게임 규칙은 그대로입니다.

## 설치

[AI 레어도](https://steamcommunity.com/sharedfiles/filedetails/?id=3867713608)와 [BaseLib](https://steamcommunity.com/sharedfiles/filedetails/?id=3737335127)을 창작마당에서 구독합니다.

- 게임 0.115.0 이상 (현재 public-beta)
- BaseLib 3.4.10 이상

### 직접 설치

창작마당을 쓸 수 없을 때는 파일을 받아 설치합니다.

1. [Releases](https://github.com/tellang/sts2-ai-rarity/releases/latest)에서 zip 파일을 받아 압축을 풉니다.
2. 게임을 끄고 `install.bat`을 실행합니다. `AiTier` 폴더를 게임의 `mods` 폴더에 직접 넣어도 됩니다.
3. BaseLib이 없으면 함께 설치합니다.

직접 설치했다가 창작마당 구독으로 바꿀 때는 `mods/AiTier` 폴더를 먼저 지워 주세요.

## 빌드

.NET 9 SDK와 게임, BaseLib가 필요합니다. `src/local.props`에 게임 DLL 폴더와 `BaseLib.dll` 폴더를 적습니다.

```xml
<Project>
  <PropertyGroup>
    <GameData>C:\Steam\steamapps\common\Slay the Spire 2\data_sts2_windows_x86_64</GameData>
    <BaseLib>C:\Steam\steamapps\workshop\content\2868840\3737335127</BaseLib>
  </PropertyGroup>
</Project>
```

```
dotnet build src -c Release
```

## 등급표 갱신

[AlphaDefect-Public](https://github.com/hmty-CHEN/AlphaDefect-Public)을 내려받은 뒤 실행하면 `src/tiers.json`이 새로 만들어집니다.

```
python3 tools/make_tiers.py <AlphaDefect-Public 폴더>
```

## 제보와 PR

버그는 [Issues](https://github.com/tellang/sts2-ai-rarity/issues)에 게임 버전, 같이 쓰는 모드, 화면 캡처와 함께 남겨 주세요. PR도 받습니다.

## 라이선스

코드는 [MIT](LICENSE)입니다. 데이터 출처와 라이선스는 [THIRD_PARTY.txt](THIRD_PARTY.txt)에 있습니다. Slay the Spire 2의 저작권은 Mega Crit에 있으며, 이 모드는 Mega Crit과 관련이 없습니다.
