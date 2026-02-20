"use client";

import { useState, useEffect, useCallback } from "react";
import "./dashboard.css";

// Types
interface Job {
  id: string;
  timestamp: string;
  status: "pending" | "success" | "rolled_back";
  instanceUsed?: string;
  delaySeconds?: number;
  processedHash?: string;
  errorMessage?: string;
}

interface ContainerHealth {
  name: string;
  status: "healthy" | "unhealthy" | "checking";
}

const MIDDLEWARE_URL = process.env.NEXT_PUBLIC_MIDDLEWARE_URL || "http://localhost:8080";
const POLL_INTERVAL = 4000;

const generateId = () => Math.random().toString(36).slice(2, 9);
const timeNow = () => new Date().toLocaleTimeString("pt-BR");

export default function Dashboard() {
  const [jobs, setJobs] = useState<Job[]>([]);
  const [containers, setContainers] = useState<ContainerHealth[]>([
    { name: "python-service-1", status: "checking" },
    { name: "python-service-2", status: "checking" },
    { name: "middleware-dotnet", status: "checking" },
  ]);
  const [isDispatching, setIsDispatching] = useState(false);
  const [optimisticSuccess, setOptimisticSuccess] = useState(false);

  // Poll middleware health
  const pollHealth = useCallback(async () => {
    try {
      const res = await fetch(`${MIDDLEWARE_URL}/execute/status`, { cache: "no-store" });
      setContainers((prev) =>
        prev.map((c) =>
          c.name === "middleware-dotnet"
            ? { ...c, status: res.ok ? "healthy" : "unhealthy" }
            : c
        )
      );
    } catch {
      setContainers((prev) =>
        prev.map((c) =>
          c.name === "middleware-dotnet" ? { ...c, status: "unhealthy" } : c
        )
      );
    }
  }, []);

  useEffect(() => {
    pollHealth();
    const interval = setInterval(pollHealth, POLL_INTERVAL);
    return () => clearInterval(interval);
  }, [pollHealth]);

  // Dispatch
  const dispatch = async () => {
    if (isDispatching) return;

    const jobId = generateId();
    setIsDispatching(true);
    setOptimisticSuccess(true);

    // Optimistic insert — aparece imediatamente como pending
    setJobs((prev) => [
      { id: jobId, timestamp: timeNow(), status: "pending" },
      ...prev,
    ]);

    try {
      const res = await fetch(`${MIDDLEWARE_URL}/execute`, { cache: "no-store" });
      const data = await res.json();

      if (res.ok) {
        setJobs((prev) =>
          prev.map((j) =>
            j.id === jobId
              ? {
                  ...j,
                  status: "success",
                  instanceUsed: data.instancia_usada,
                  delaySeconds: data.python_data?.delay_seconds,
                  processedHash: data.python_data?.processed_hash,
                }
              : j
          )
        );
        // Marca a instância usada como healthy
        if (data.instancia_usada) {
          const name = data.instancia_usada.includes("1")
            ? "python-service-1"
            : "python-service-2";
          setContainers((prev) =>
            prev.map((c) => (c.name === name ? { ...c, status: "healthy" } : c))
          );
        }
      } else {
        // Rollback — middleware falhou após retentativas
        setJobs((prev) =>
          prev.map((j) =>
            j.id === jobId
              ? {
                  ...j,
                  status: "rolled_back",
                  errorMessage: data.mensagem || `Erro ${res.status}`,
                }
              : j
          )
        );
      }
    } catch {
      // Rollback — middleware inacessível
      setJobs((prev) =>
        prev.map((j) =>
          j.id === jobId
            ? { ...j, status: "rolled_back", errorMessage: "Middleware inacessível" }
            : j
        )
      );
    } finally {
      setIsDispatching(false);
      setTimeout(() => setOptimisticSuccess(false), 2000);
      pollHealth();
    }
  };

  const healthyCount = containers.filter((c) => c.status === "healthy").length;

  const btnClass = [
    "btn",
    optimisticSuccess ? "btn-success" : "",
    isDispatching && !optimisticSuccess ? "btn-loading" : "",
  ]
    .filter(Boolean)
    .join(" ");

  return (
    <div className="page">
      <header>
        <h1>Matrix Architect</h1>
        <p className="subtitle">Resilience Dashboard</p>
      </header>

      <div className="grid">

        {/* ── Status dos Serviços ── */}
        <section className="card">
          <h2>Status dos Serviços</h2>
          <p className="card-sub">
            {healthyCount} de {containers.length} serviços ativos
          </p>
          <div className="services">
            {containers.map((c) => (
              <div key={c.name} className="service-row">
                <span className={`dot dot-${c.status}`} />
                <span className="service-name">{c.name}</span>
                <span className={`badge badge-${c.status}`}>{c.status}</span>
              </div>
            ))}
          </div>
        </section>

        {/* ── Executar Job ── */}
        <section className="card">
          <h2>Executar Job</h2>
          <p className="card-sub">
            Dispara o pipeline completo: Python → .NET → Supabase.
            A interface atualiza antes da resposta chegar (Optimistic UI).
          </p>
          <button className={btnClass} onClick={dispatch} disabled={isDispatching}>
            {optimisticSuccess
              ? "✓  Job enviado com sucesso"
              : isDispatching
              ? "Processando..."
              : "Executar"}
          </button>
        </section>

        {/* ── Histórico de Jobs ── */}
        <section className="card card-full">
          <h2>Histórico de Jobs</h2>
          <p className="card-sub">
            {jobs.length} job{jobs.length !== 1 ? "s" : ""} disparados
          </p>

          {jobs.length === 0 ? (
            <p className="empty">Nenhum job disparado ainda. Clique em Executar.</p>
          ) : (
            <div className="job-list">
              {jobs.map((job) => (
                <div key={job.id} className={`job job-${job.status}`}>
                  <div className="job-top">
                    <span className="job-id">#{job.id}</span>
                    <span className="job-time">{job.timestamp}</span>
                    <span className={`badge badge-${job.status}`}>
                      {job.status === "rolled_back" ? "rollback" : job.status}
                    </span>
                  </div>

                  {job.status === "pending" && (
                    <div className="progress-bar">
                      <div className="progress-fill" />
                    </div>
                  )}

                  {job.status === "success" && (
                    <div className="job-details">
                      {job.instanceUsed && (
                        <span>Instância: <strong>{job.instanceUsed}</strong></span>
                      )}
                      {job.delaySeconds && (
                        <span>Delay: <strong>{job.delaySeconds}s</strong></span>
                      )}
                      {job.processedHash && (
                        <span className="hash">Hash: {job.processedHash.slice(0, 20)}…</span>
                      )}
                    </div>
                  )}

                  {job.status === "rolled_back" && (
                    <p className="job-error">↩ {job.errorMessage}</p>
                  )}
                </div>
              ))}
            </div>
          )}
        </section>
      </div>
    </div>
  );
}
