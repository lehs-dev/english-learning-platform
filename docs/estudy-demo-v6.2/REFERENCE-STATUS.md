# V6.2 — source tham chiếu đã nhập và kiểm tra

- Source nằm ngay tại docs/estudy-demo-v6.2/: package.json, package-lock.json, index.html, src/, public/, docs/, tests/. Không cần ZIP hay thư mục lồng thêm.
- Chủ dự án push e000712f6c70fa2fe833fa45c729e2a30dc57345. 115 file gốc khớp manifest đường dẫn/Git blob SHA/kích thước (2,549,743 byte), thêm package-lock.json 33,739 byte, lockfile v3, React 18.3.1 và Vite 5.4.21. Di chuyển bằng Git blobs, không đổi nội dung. Không node_modules/dist/.git.
- ZIP nguồn SHA-256 686e625ed207b26df75b12eb7230f5d546c4ece430db66cd3bf3944b76b7a7d4; manifest gốc SHA-256 7fc08039b21e6da1185bdcfc83b6dbb72c372ca2f9e76bf09aa4d20e394d6554. 3 MP4, 6 VTT, 14 preview ảnh, source/test/docs đầy đủ.
- ZIP integrity PASS. Chạy lại node --test --test-concurrency=1 tests/*.test.mjs trên bản gốc khớp blob: 80/80 PASS, 0 fail. Chưa Vite build/.NET/SQL/Chromium tích hợp. QA-V6.2 gốc ghi offline dependency bị chặn; lockfile giúp npm ci nhưng vẫn cần build thực tế.
- File source gốc giữ nguyên. AGENTS.md và ghi chú này là chỉ thị mới. Reference không phải app chính; adopt vào client/, không dùng mock persistence làm runtime thật.
