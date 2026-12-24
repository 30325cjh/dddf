# SWF Player

Windows x64용 SWF 게임 실행기 프로젝트입니다.

- 소스와 빌드 스크립트: [SWFPlayer_Source_and_Build.zip](SWFPlayer_Source_and_Build.zip)
- 자동 빌드: GitHub Actions의 **Build Windows single EXE**
- 빌드 결과: Actions 실행의 Artifacts에서 `SWFPlayer-win-x64` 다운로드

이 프로젝트는 오픈소스 Flash 에뮬레이터 Ruffle 0.8.0 데스크톱 엔진을 단일 실행 파일에 내장하도록 구성되어 있습니다. 첫 빌드 시 공식 Ruffle 배포 파일을 내려받으며, 생성된 EXE는 첫 실행에서 엔진을 로컬 앱 데이터 폴더에 압축 해제합니다.

모든 SWF가 완벽하게 작동하는 것은 아닙니다. Ruffle의 Flash / ActionScript 호환성 범위에 따라 실행 결과가 다를 수 있습니다.

## 라이선스

실행기 코드는 MIT 라이선스이며, Ruffle 및 관련 구성 요소는 각자의 라이선스를 따릅니다. 자세한 내용은 소스 ZIP의 THIRD_PARTY_NOTICES.txt를 확인하세요.
