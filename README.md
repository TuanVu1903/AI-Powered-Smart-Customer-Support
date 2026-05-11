# AI-Powered Smart Customer Support System

AI-powered e-commerce customer support platform integrating **LLM, RAG, Computer Vision, Recommendation Systems, and Microservices Architecture** to enhance customer experience, semantic product search, and intelligent automation.

> Graduation Project — Ho Chi Minh City University of Natural Resources and Environment
> Developed by **Nguyen Tuan Vu** 

---

# Overview

This project focuses on building a modern intelligent customer support ecosystem for e-commerce platforms by integrating multiple AI technologies into a unified microservices-based architecture.

The system combines:

*  Context-aware RAG Chatbot
*  Semantic & Image-based Product Search
*  AI Recommendation Engine
*  Voice Assistant
*  Sign Language Recognition
*  Scalable Microservices Architecture

The goal is to improve customer interaction, automate support workflows, and provide intelligent product discovery for Vietnamese e-commerce systems. 

---

# Key Features

##  RAG-based Intelligent Chatbot

* Retrieval-Augmented Generation (RAG) architecture
* Context-aware conversational responses
* Vietnamese language support
* Semantic document retrieval
* Reduced hallucination through knowledge-grounded responses

### Technologies

* LangChain
* LLM / Ollama
* Embedding Models
* Vector Database
* FastAPI

---

##  Image-based Product Search

Users can upload product images to find visually similar products.

### Features

* CNN-based feature extraction
* ResNet50 embedding pipeline
* Vector similarity search
* Elasticsearch integration
* Semantic keyword retrieval

### AI Pipeline

```text
Image → Feature Extraction → Vector Embedding → Similarity Search → Ranked Results
```

---

##  Recommendation System

Hybrid recommendation engine combining:

* Apriori association rules
* Embedding-based semantic recommendation
* User behavior analysis
* Related product suggestion

---

## 🎤 Voice Assistant

* Voice-driven customer interaction
* Natural language command processing
* Hands-free shopping experience
* Integrated with chatbot workflows

---

##  Sign Language Recognition

Accessibility-focused module for hearing-impaired users.

### Features

* Real-time sign recognition
* AI-based gesture classification
* Product interaction support
* Inclusive customer experience

---

# System Architecture

The platform is designed using a **Microservices Architecture** to ensure scalability, modularity, and independent deployment. 

## Core Services

```text
API Gateway
│
├── Ecommerce Service
├── RAG Chatbot Service
├── Search Service
├── Recommendation Service
├── Voice Agent Service
├── Sign Language Recognition Service
└── Authentication Service
```

---

# Tech Stack

## Backend

* ASP.NET Core
* FastAPI
* RESTful APIs

## AI / Machine Learning

* LLM
* RAG
* LangChain
* CNN (ResNet50)
* Embedding Models
* Ollama

## Search & Retrieval

* Elasticsearch
* Vector Search
* Semantic Retrieval

## Database

* SQL Server
* MongoDB Atlas
* Vector Database

## Frontend

* HTML
* CSS
* JavaScript
* Bootstrap
* jQuery

## DevOps & Tools

* Docker
* GitHub
* Postman
* Render

---

# Project Objectives

* Build an intelligent customer support ecosystem for e-commerce platforms
* Enhance semantic product discovery using AI
* Reduce manual customer support workload
* Improve recommendation accuracy and personalization
* Support Vietnamese language processing
* Create scalable AI-ready architecture for future expansion

---

# Research Contributions

This project integrates multiple AI components into a unified real-world platform:

* Large Language Models (LLM)
* Retrieval-Augmented Generation (RAG)
* CNN-based visual search
* Recommendation systems
* Voice interaction
* Accessibility AI

The project also focuses on practical deployment using Vietnamese datasets and open-source technologies. 

---

# Screenshots

## Features Demonstrated

* Semantic chatbot interaction
* Image-based search results
* Product recommendation workflow
* Voice assistant interaction
* Sign language recognition
* VNPay payment integration
* E-commerce product management

---

# Future Improvements

* Fine-tuning Vietnamese LLMs
* Multi-modal AI interaction
* Real-time recommendation optimization
* Kubernetes deployment
* CI/CD pipeline enhancement
* Advanced analytics dashboard
* AI agent orchestration

---

# Author

## Nguyen Tuan Vu

AI / Backend Software Engineer

* GitHub: [https://github.com/TuanVu1903](https://github.com/TuanVu1903)
* Email: [ntuanvu1903@gmail.com](mailto:ntuanvu1903@gmail.com)

---

# Academic Information

**University:** Ho Chi Minh City University of Natural Resources and Environment
**Major:** Information Systems (E-commerce)
**Graduation Project:** AI-Powered Smart Customer Support System 
