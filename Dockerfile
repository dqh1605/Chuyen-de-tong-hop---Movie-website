# Giai đoạn 1: build và publish
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY MovieTicket.csproj .
RUN dotnet restore MovieTicket.csproj /p:UseAppHost=false
COPY . .
RUN dotnet publish MovieTicket.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# Giai đoạn 2: chạy ứng dụng (image Linux nhẹ, không chứa SDK)
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
# Liên kết package trên GitHub Container Registry với repo, để workflow có quyền ghi
LABEL org.opencontainers.image.source="https://github.com/dqh1605/Chuyen-de-tong-hop---Movie-website"
LABEL org.opencontainers.image.description="Website xem phim truc tuyen"
WORKDIR /app
COPY --from=build /app/publish .
# Thư mục video được gắn vào từ bên ngoài, không nằm trong image
RUN mkdir -p /app/VideosStorage && chown app /app/VideosStorage
USER app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "MovieTicket.dll"]
