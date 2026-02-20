# importações
import random # para gerar um numero aletório e assim simular o erro em 20% dos casos
import time # para gerar um delay aleatório do sistema
import json
import hashlib # para criptografar os dados
from fastapi import FastAPI, HTTPException # FastAPI = cria a api; HTTPException = usado para lançar o erro 503
from pydantic import BaseModel # usado para validar os dados da req

app = FastAPI() #cria o servidor

# definição da req esperada
class ProcessRequest(BaseModel):
    input_data: str


# endpoint get usado para o docker ver se o container está vivo/ativo
@app.get("/health")
def health():
    return {"status": "healthy"}

# endpoint post do serviço que será testado
@app.post("/process")
def process_data(request: ProcessRequest):
    
    # delay para simular um processo pesado, que normalmente demoraria um tempo
    delay = random.uniform(1, 5)
    time.sleep(delay)
    
    # gerador de numero aleatório para falhar em 20% das vezes
    if random.random() < 0.2:
        raise HTTPException(status_code=503, detail="Service Unvailable")
    
    # simulação do processo real
    result_hash = hashlib.sha256(request.input_data.encode()).hexdigest()
    
    payload = {
        "original": request.input_data,
        "processed_hash": result_hash,
        "delay_seconds": round(delay, 2)
    }
    
    # Calcula o integrity_hash sobre o payload com chaves ordenadas
    # sort_keys=True é essencial — garante que a ordem seja sempre a mesma
    canonical = json.dumps(payload, sort_keys=True, separators=(',', ':'))
    integrity_hash = hashlib.sha256(canonical.encode()).hexdigest()

    # Agora adiciona o hash ao payload e retorna
    payload["integrity_hash"] = integrity_hash
    return payload

# usei o uvicorn para testar local antes de confirar as portas pelo docker