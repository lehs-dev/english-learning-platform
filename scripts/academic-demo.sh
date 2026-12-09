#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/.."

memory_check() {
  if [[ -r /proc/meminfo ]]; then
    awk '
      /^MemTotal:/ { total = $2 }
      /^MemAvailable:/ { available = $2 }
      END {
        printf "RAM khả dụng %.1f GiB\n", available / 1048576
        if (available < 2621440 || available / total <= 0.15) exit 1
      }
    ' /proc/meminfo
  fi
}

action="${1:-}"
compose_app=(docker compose -f compose.yaml -f compose.demo.yaml -f compose.app.yaml)
case "$action" in
  up|sql|seed|reset|api) ;;
  down) exec "${compose_app[@]}" down ;;
  *) echo "Dùng: bash scripts/academic-demo.sh {up|down|sql|seed|reset|api}" >&2; exit 2 ;;
esac

if ! memory_check; then
  echo "Máy đang thiếu RAM cho phiên demo. Thử lại khi tài nguyên khả dụng." >&2
  exit 1
fi
if [[ "$action" == up ]]; then
  "${compose_app[@]}" config --quiet
  "${compose_app[@]}" build backend
  memory_check
  "${compose_app[@]}" build frontend
  memory_check
  exec "${compose_app[@]}" up -d --no-build --wait
fi

: "${MSSQL_SA_PASSWORD:?Export MSSQL_SA_PASSWORD cho SQL Server local}"
export MSSQL_PORT="${MSSQL_PORT:-1433}"
if [[ ! "$MSSQL_PORT" =~ ^[0-9]{1,5}$ ]] || (( 10#$MSSQL_PORT < 1 || 10#$MSSQL_PORT > 65535 )); then
  echo "MSSQL_PORT phải là cổng trong dải 1–65535." >&2
  exit 2
fi

if [[ "$action" == sql ]]; then
  compose=(docker compose -p estudy-v62-academic -f compose.yaml -f compose.demo.yaml)
  "${compose[@]}" config --quiet
  "${compose[@]}" up -d sqlserver
  for (( attempt = 1; attempt <= 30; attempt++ )); do
    if "${compose[@]}" exec -T sqlserver sh -c '
      SQLCMDPASSWORD="$MSSQL_SA_PASSWORD" /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -Q "SELECT 1"
    ' >/dev/null 2>&1; then
      echo "SQL Server demo đã sẵn sàng."
      exit 0
    fi
    sleep 2
  done
  echo "SQL Server chưa sẵn sàng. Xem docker compose -p estudy-v62-academic logs sqlserver." >&2
  exit 1
fi

quoted_password="${MSSQL_SA_PASSWORD//\"/\"\"}"
export ConnectionStrings__StudyDb="Server=tcp:127.0.0.1,$MSSQL_PORT;Database=EStudyM0DemoV62;User Id=sa;Password=\"$quoted_password\";Encrypt=True;TrustServerCertificate=True"
unset quoted_password
export ASPNETCORE_ENVIRONMENT=Development DOTNET_ENVIRONMENT=Development
api=(env 'Logging__LogLevel__Microsoft.EntityFrameworkCore=Warning' dotnet run --project src/EStudy.Api -c Release --no-build --launch-profile http)

case "$action" in
  seed) exec "${api[@]}" -- --seed-demo ;;
  reset) exec "${api[@]}" -- --reset-demo ;;
  api) exec "${api[@]}" ;;
esac
