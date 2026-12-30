# DrawPad for Windows

iPad를 같은 Wi-Fi의 Windows PC에 연결해 마우스 입력 방식의 무선 그림 태블릿으로 사용하는 앱입니다.

## 사용법
1. Windows에서 DrawPad.exe를 실행합니다.
2. PC와 iPad를 같은 Wi-Fi에 연결합니다.
3. iPad 카메라로 PC 화면의 QR 코드를 스캔하고 Safari에서 엽니다.
4. PC에서 그림 프로그램을 열고, iPad 화면에 Apple Pencil을 대고 움직입니다.

## 입력 방식
- 펜/손가락이 닿으면 왼쪽 마우스 버튼을 누릅니다.
- 닿은 채 움직이면 커서를 이동하며 드래그합니다.
- 펜을 떼면 왼쪽 버튼을 놓습니다.
- 필압은 지원하지 않습니다.
- PC의 주 모니터 비율에 맞춰 iPad 작업 영역이 자동 조절됩니다.

## 참고
- PC와 iPad는 동일한 Wi-Fi에 있어야 합니다.
- 첫 실행 때 Windows 방화벽이 묻는다면 개인 네트워크 허용을 선택하세요.
- 게스트 Wi-Fi/AP 격리가 켜진 네트워크에서는 기기간 연결이 막힐 수 있습니다.
- 다중 모니터 전체가 아니라 주 모니터를 대상으로 합니다.

## 직접 빌드
Windows에 Python 3.12를 설치한 뒤 build_exe.bat를 실행하면 dist\\DrawPad.exe가 생성됩니다.
